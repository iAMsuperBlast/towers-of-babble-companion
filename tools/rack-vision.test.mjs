import assert from 'node:assert/strict';
import test from 'node:test';
import { calibrateRack, locateRack, recognizeRack } from './rack-vision.mjs';

const yellow = [240, 219, 152, 255];
const highlighted = [163, 205, 226, 255];
const ink = [20, 20, 20, 255];
const glyphs = {
  L: ['10000', '10000', '10000', '10000', '11111'],
  T: ['11111', '00100', '00100', '00100', '00100'],
  U: ['10001', '10001', '10001', '10001', '11111'],
};

function rackFrame(letters, scale, verticalOffset = 0, highlightIndex = -1) {
  const width = 640 * scale;
  const height = 300 * scale + verticalOffset;
  const data = new Uint8Array(width * height * 4).fill(225);
  const fill = (x, y, w, h, color) => {
    for (let row = y; row < y + h; row++) {
      for (let col = x; col < x + w; col++) data.set(color, (row * width + col) * 4);
    }
  };
  for (const [index, letter] of [...letters].entries()) {
    const x = (156 + index * 34) * scale;
    const y = 256 * scale + verticalOffset;
    fill(x, y, 30 * scale, 30 * scale, index === highlightIndex ? highlighted : yellow);
    for (const [row, pixels] of glyphs[letter]?.entries() ?? []) {
      for (const [col, pixel] of [...pixels].entries()) {
        if (pixel === '1') fill(x + (7 + col * 3) * scale, y + (7 + row * 3) * scale, 3 * scale, 3 * scale, ink);
      }
    }
    fill(x + 26 * scale, y + 26 * scale, scale, scale, ink);
  }
  return { width, height, data };
}

test('tracks order and duplicate tiles after a resize and shifted origin', () => {
  const templates = calibrateRack(rackFrame('LTUU', 2), 'LTUU');
  const result = recognizeRack(rackFrame('ULTU', 1, 18), templates);
  assert.equal(result.letters, 'ULTU');
  assert.equal(result.tiles[0].y, 274);
});

test('uses the spacing of neighboring tiles to recover an interior highlight', () => {
  const templates = calibrateRack(rackFrame('LTUU', 2), 'LTUU');
  const result = recognizeRack(rackFrame('ULUTU', 1, 18, 3), templates);
  assert.equal(result.letters, 'ULUTU');
  assert.deepEqual(result.tiles.map(tile => Boolean(tile.inferred)), [false, false, false, true, false]);
});

test('keeps a visually located tile with no readable glyph as unknown', () => {
  const templates = calibrateRack(rackFrame('LTUU', 2), 'LTUU');
  const frame = rackFrame('UL U', 1);
  assert.equal(locateRack(frame).length, 4);
  assert.equal(recognizeRack(frame, templates).letters, 'UL?U');
});
