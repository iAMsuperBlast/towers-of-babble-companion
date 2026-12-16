// Phase 1 prototype for decoded RGBA window frames. Templates come from a
// caller-supplied, labeled capture and are kept in memory by this module.
const glyphWidth = 20;
const glyphHeight = 24;

function components(mask, width, height, visit) {
  const queue = new Int32Array(mask.length);
  for (let start = 0; start < mask.length; start++) {
    if (!mask[start]) continue;
    mask[start] = 0;
    queue[0] = start;
    let count = 1;
    let left = width, right = 0, top = height, bottom = 0;
    for (let index = 0; index < count; index++) {
      const pixel = queue[index];
      const x = pixel % width;
      const y = Math.floor(pixel / width);
      left = Math.min(left, x);
      right = Math.max(right, x);
      top = Math.min(top, y);
      bottom = Math.max(bottom, y);
      const neighbors = [
        x > 0 ? pixel - 1 : -1,
        x + 1 < width ? pixel + 1 : -1,
        y > 0 ? pixel - width : -1,
        y + 1 < height ? pixel + width : -1,
      ];
      for (const next of neighbors) {
        if (next < 0 || !mask[next]) continue;
        mask[next] = 0;
        queue[count++] = next;
      }
    }
    visit({ x: left, y: top, w: right - left + 1, h: bottom - top + 1 }, queue.subarray(0, count));
  }
}

function median(values) {
  const sorted = [...values].sort((a, b) => a - b);
  return sorted[Math.floor(sorted.length / 2)];
}

function fillInteriorGaps(row) {
  if (row.length < 3) return row;
  const tileWidth = median(row.map(box => box.w));
  const adjacent = row.slice(1).map((box, index) => box.x - row[index].x)
    .filter(gap => gap >= tileWidth * 0.95 && gap <= tileWidth * 1.45);
  if (adjacent.length < 2) return row;
  const pitch = median(adjacent);
  const slots = [row[0]];
  for (let index = 1; index < row.length; index++) {
    const before = row[index - 1];
    const after = row[index];
    const gap = after.x - before.x;
    const steps = Math.round(gap / pitch);
    if (steps > 1 && steps <= 4 && Math.abs(gap - steps * pitch) <= pitch * 0.2) {
      for (let step = 1; step < steps; step++) {
        slots.push({
          x: Math.round(before.x + gap * step / steps),
          y: Math.round((before.y + after.y) / 2),
          w: Math.round((before.w + after.w) / 2),
          h: Math.round((before.h + after.h) / 2),
          inferred: true,
        });
      }
    }
    slots.push(after);
  }
  return slots;
}

export function locateRack(frame) {
  const { width, height, data } = frame;
  if (!Number.isSafeInteger(width) || !Number.isSafeInteger(height) ||
      width < 1 || height < 1 || data.length !== width * height * 4) {
    throw new TypeError('Expected a decoded RGBA frame');
  }
  const left = Math.floor(width * 0.18);
  const top = Math.floor(height * 0.76);
  const scanWidth = Math.ceil(width * 0.89) - left;
  const scanHeight = height - top;
  const mask = new Uint8Array(scanWidth * scanHeight);
  for (let y = 0; y < scanHeight; y++) {
    for (let x = 0; x < scanWidth; x++) {
      const offset = ((y + top) * width + x + left) * 4;
      const red = data[offset], green = data[offset + 1], blue = data[offset + 2];
      if (red > 142 && red - blue > 17 && green - blue > 13 && Math.abs(red - green) < 54) {
        mask[y * scanWidth + x] = 1;
      }
    }
  }
  const candidates = [];
  components(mask, scanWidth, scanHeight, (box, points) => {
    const { x, y, w, h } = box;
    if (w >= 12 && h >= 12 && w < height * 0.11 && h < height * 0.11 &&
        w / h > 0.72 && w / h < 1.38 && points.length / (w * h) > 0.58) {
      candidates.push({ x: x + left, y: y + top, w, h });
    }
  });
  let row = [];
  for (const anchor of candidates) {
    const group = candidates.filter(box =>
      Math.abs(anchor.y - box.y) < anchor.h * 0.25 &&
      Math.abs(anchor.h - box.h) < anchor.h * 0.27 &&
      Math.abs(anchor.w - box.w) < anchor.w * 0.27);
    if (group.length > row.length) row = group;
  }
  return fillInteriorGaps(row.sort((a, b) => a.x - b.x));
}

function readGlyph({ width, data }, box) {
  const mask = new Uint8Array(box.w * box.h);
  for (let y = Math.floor(box.h * 0.12); y < Math.ceil(box.h * 0.82); y++) {
    for (let x = Math.floor(box.w * 0.12); x < Math.ceil(box.w * 0.88); x++) {
      const offset = ((box.y + y) * width + box.x + x) * 4;
      if (data[offset] + data[offset + 1] + data[offset + 2] < 350) mask[y * box.w + x] = 1;
    }
  }
  let bounds, body = [];
  components(mask, box.w, box.h, (component, points) => {
    if (points.length <= body.length) return;
    bounds = component;
    body = points.slice();
  });
  if (body.length < 8 || bounds.h - 1 < box.h * 0.22 || bounds.h - 1 > box.h * 0.7) return null;
  const shape = new Set(body);
  const bits = new Uint8Array(glyphWidth * glyphHeight);
  for (let y = 0; y < glyphHeight; y++) {
    for (let x = 0; x < glyphWidth; x++) {
      const sourceX = Math.round(bounds.x + (bounds.w - 1) * (x + 0.5) / glyphWidth);
      const sourceY = Math.round(bounds.y + (bounds.h - 1) * (y + 0.5) / glyphHeight);
      bits[y * glyphWidth + x] = Number(shape.has(sourceY * box.w + sourceX));
    }
  }
  return { bits, ratio: bounds.w / bounds.h };
}

export function calibrateRack(frame, letters) {
  const boxes = locateRack(frame);
  if (!/^[A-Z]+$/.test(letters) || letters.length !== boxes.length) {
    throw new Error('Calibration letters must match the located tiles, in order');
  }
  return boxes.map((box, index) => {
    const glyph = readGlyph(frame, box);
    if (!glyph) throw new Error(`Unreadable calibration tile ${index + 1}`);
    return { letter: letters[index], glyph };
  });
}

function difference(a, b) {
  let best = Infinity;
  for (let dy = -1; dy <= 1; dy++) {
    for (let dx = -1; dx <= 1; dx++) {
      let mismatch = 0;
      for (let y = 0; y < glyphHeight; y++) {
        for (let x = 0; x < glyphWidth; x++) {
          const xx = x + dx, yy = y + dy;
          const shifted = xx >= 0 && xx < glyphWidth && yy >= 0 && yy < glyphHeight
            ? b.bits[yy * glyphWidth + xx] : 0;
          mismatch += Number(a.bits[y * glyphWidth + x] !== shifted);
        }
      }
      best = Math.min(best, mismatch / a.bits.length);
    }
  }
  return best + 0.2 * Math.abs(a.ratio - b.ratio);
}

export function recognizeRack(frame, templates) {
  const tiles = locateRack(frame).map(box => {
    const glyph = readGlyph(frame, box);
    if (!glyph) return { ...box, letter: '?' };
    const ranked = templates.map(template => ({
      letter: template.letter,
      score: difference(glyph, template.glyph),
    })).sort((a, b) => a.score - b.score);
    const [best] = ranked;
    const runnerUp = ranked.find(candidate => candidate.letter !== best?.letter);
    const match = best && best.score <= 0.22 && (!runnerUp || runnerUp.score - best.score >= 0.045);
    return { ...box, letter: match ? best.letter : '?', score: best?.score };
  });
  const letters = tiles.map(tile => tile.letter).join('');
  return { letters, tiles };
}
