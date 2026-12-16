# Quest filters

This inventory covers all 34 run quest kinds in the installed Steam build 27163748. The local managed assembly's enum matches the 34 kinds in the community roster for build 26603191. The implemented rules below were verified against the installed build's word-formation predicates and quest titles. [Community quest roster](https://towersofbabble.nozomi.wiki/w/Quests_and_Scoring)

## Implemented checkboxes

The collapsible **Quest filters** section contains seven spelling patterns. Each enabled checkbox narrows the word list alongside the other filters. The player selects the patterns that match the quests visible in the game.

| Checkbox | Game quest kind | Verified rule |
| --- | --- | --- |
| Triple letter | TripleLetterWords | A letter appears at least three times anywhere. |
| Quadruple letter | QuadLetterWord | A letter appears at least four times anywhere. |
| Double pair | TwoPairWords | Two different letters each occur at least twice. |
| Y as the only vowel | YOnlyVowel | Includes Y and excludes A, E, I, O and U. |
| Vowel-heavy | OneConsonant6 | At least six letters and at most two consonant occurrences. The generated quest uses variant 1. A, E, I, O, U and Y count as vowels. |
| Bookended | BeginEndSame | The first and last letters match. |
| Palindrome | Palindromes | At least three letters, with the same spelling forwards and backwards. |

The results show candidates for one play. A quest that asks for several formations still takes several plays. The tests cover individual predicates and their overlap with each other and other solver filters.

## Use the existing filters

| Quest kinds | Control |
| --- | --- |
| UseLetterRare, UseLetterHigh, UseLetterMid, UseLetterCommon | Enter the letter from the current quest in **Contains**. The visible quest determines the letter and remaining count. The roster documents the rare-letter variant as disabled in the older build. |
| Words7Plus, Words8Plus, Word8Plus, Word12Plus | Set **Min length** to the specified length. |
| WordsExactly3, WordsExactly4, WordsExactly5, WordsExactly6, WordsExactly7 | Set minimum and maximum length to the same number. |
| Word15Score | Set **Min points** to 14 for the installed build's 14-point quest. |
| SpecificWord | Enter the visible target spelling in **Starts with** and set the maximum length to its length. |

## Keep outside the checkbox list

| Quest kinds | Reason |
| --- | --- |
| BuildingsDestroyed, MineNodes | They measure events on the map. |
| HoldWood, HoldOre, HoldCrystal | They measure current resources. |
| AllBuildings2Mods, ControlThreeSame, ThreeClassBuildings | They measure the player's built board and its active modifiers or classes. |
| DefinitionWord | The clue is the challenge. Leave the answer to the player. |
| RackClears | It measures a game event. Emptying the visible rack in one word is a possible future convenience once staging and refill rules are verified. |
| MetaWord8Plus | It concerns a separate meta word and state outside the active rack. |
| CursedWordsMade | It would require exposing a curated set of words and handling a special submission path. |

Communal and mastery objectives sit outside the 34 run quest kinds. This plan makes no claim about which community objectives are currently active and leaves in-game hint selection with the game.
