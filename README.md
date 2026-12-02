# Berzerk Audio

*Intruder alert! Intruder alert!*

A C# port of the Berzerk audio board. The maze, the robots, and Evil Otto stay in the arcade cabinet. What lives here is the part you hear: the voice that calls you a chicken, and the effects generator that fires, explodes, and hands out an extra life.

Berzerk (Stern Electronics, 1980) was designed and programmed by Alan McNeil. You run a stick figure through electrified mazes while eight robots try to corner you. Wait too long and Evil Otto, a bouncing smile, comes through the walls after you. The game would have been a sharp shooter either way. The voice is why people still imitate it.

The robots do not speak sentences. They concatenate a few dozen words burned into a speech ROM, then change the chip's clock so the next robot sounds a little meaner than the last. The shots and explosions are a separate circuit, the same Exidy-derived sound hardware Stern used on the board, played by a tiny bytecode interpreter in the game ROM.

This repository emulates both halves and mixes them the way the board does. A small test harness plays a phrase or an effect, then flips a coin.

## The voice

The vocabulary is short, and every line in the game is built from it.

| | |
| --- | --- |
| 0 | HELP |
| 1 | KILL |
| 2 | ATTACK |
| 3 | CHARGE |
| 4 | GOT |
| 5 | SHOOT |
| 6 | GET |
| 7 | IS |
| 8 | ALERT |
| 9 | DETECTED |
| 10 | THE |
| 11 | IN |
| 12 | IT |
| 13 | THERE |
| 14 | WHERE |
| 15 | HUMANOID |
| 16 | COINS |
| 17 | POCKET |
| 18 | INTRUDER |
| 19 | NO |
| 20 | ESCAPE |
| 21 | DESTROY |
| 22 | MUST |
| 23 | NOT |
| 24 | CHICKEN |
| 25 | FIGHT |
| 26 | LIKE |
| 27 | A |
| 28 | ROBOT |

Those indices are what the Z80 writes. The harness speaks the lines people remember, at a random pitch:

> INTRUDER ALERT. INTRUDER ALERT.
>
> THE HUMANOID MUST NOT ESCAPE.
>
> CHICKEN. FIGHT LIKE A ROBOT.
>
> COINS DETECTED IN POCKET.

The 1982 sequel Frenzy uses the same speech ROM. Word 18 is `INTRUDER`, and the ROM still begins with the bytes this port checks: a 4K image whose first control byte for that word is `0x49` (voiced, sounding, not the last syllable).

## Two circuits on one board

The game reaches the board through I/O ports `$40`–`$47`. `BerzerkAudio` is that window.

```
Z80  ports $40-$47
        |
        +-- $40 $41 $42 $43 $45 $47   MC6840 programmable timer
        |
        +-- $44                       TSI S14001A speech
        |
        +-- $46                       effects latch
                                      bits 7-6 pick the register
```

Port `$44` is a packed command. Bits 7–6 select it:

| Bits 7–6 | What the lower bits do |
| --- | --- |
| `00` | Speak the word in bits 5–0 |
| `01` | Volume in bits 5–3, clock divisor in bits 2–0 |
| `10`, `11` | Not wired on the VSU-1000 |

A word and its pitch are two writes. The harness does what the game does: set the clock, then latch the word and pulse start. The speech chip holds BUSY until the word finishes. The game watches that bit before it feeds the next word, and so does `SpeechSequencer`.

Effects and speech are mixed in `RenderSamples`. Effects are scaled by `0.33`, then the speech DAC is added on top. That gain matches the route into the final mix.

## S14001A

The voice is a Telesensory Systems S14001A. TSI built it for reading aids. Stern put it on the VSU-1000 and pointed a 4K ROM at it. It is a delta modulator with a parameter stream, which is why Berzerk sounds buzzy and urgent rather than like a later LPC chip.

Each word index is a 12-bit pointer into that ROM. The chip fetches it in two nibbles, then walks a control byte and a run of slope data:

| Control bit | Meaning |
| --- | --- |
| 7 | Stop. This syllable is the last one. |
| 6 | Voiced. The slope bits are read as a pitched source. |
| 5 | Silence. The DAC holds while the length counts down. |
| 4–0 | Length and repeat. How long this chunk plays, and how many times. |

The DAC itself only has a handful of levels. A small PLA picks an increment of 0, 1, or 3 from the current slope and the previous one, then adds or subtracts. Two-phase registers copy that state the way the silicon does: phase 2 is what the next phase 1, and the DAC, actually hold.

Pitch is the clock. A 10 MHz source is divided by 4, then by `(16 - divisor)` and by 8:

```
clock = 2.5 MHz / (16 - divisor) / 8
```

`divisor` is the three bits from port `$44`. A faster clock hurries the same deltas through the DAC, so the word comes out higher and shorter. Reset writes volume 0 and the slowest clock, the same write the game makes.

## Effects

Shots, explosions, the death buzz, and the extra-life jingle do not come from the speech chip. They come from an MC6840 and a 128-bit noise shift register, clocked at the NTSC colorburst divided by 4:

```
3.579545 MHz / 4
```

That is the Exidy sound device. Three timer channels each have a period and a volume of 0–7. Any channel can run from the master clock or from the noise generator. Channel 0 can be muted. The noise source is four 32-bit shift registers; a tap on that stream is what makes the explosions hiss instead of beep.

The game does not poke the timer from gameplay code for each zap. An NMI handler runs a bytecode program out of ROM `$33D3`–`$35AE`, once per NMI, and a routine called `C.LOAD` copies a page of phantom registers onto the real chip.

The NMI rate is the video timing. Eight NMIs per frame, a 5 MHz pixel clock, and a 320×262 frame:

```
NMI rate = 5_000_000 / (320 * 262) * 8
```

`FXSequencer` steps the script on that schedule. Each step executes until opcode `TICK` or `STOP`, then writes the latches.

| Opcode | Mnemonic | Effect |
| --- | --- | --- |
| `0` | STOP | End the effect |
| `1` | TICK | Yield until the next NMI |
| `2` | BRANCH | Signed relative branch |
| `3` | LOOP | Decrement a RAM byte and branch while it is nonzero |
| `6` | store byte | Write one byte to the phantom page |
| `7` | store word | Write a little-endian word |
| `10` | add byte | Add a signed byte in place |
| `11` | add word | Add a signed word in place |
| `14` | fill bytes | Copy a run of bytes |
| `15` | fill words | Copy a run of words |

The phantom page sits at `$0800`. Timer control lives at `$0878`, the three periods at `$087B`, and the noise-select plus volume bytes at `$0881`. `C.LOAD` writes the MC6840 in the order the hardware requires: timer 2's control with the reset bit set, then the other controls, then the three period latches, then the four effects-latch bytes. The scripts only ever touch that RAM page. Anything else throws.

The five effects, and the ROM address each one starts at:

| Effect | Entry |
| --- | --- |
| Player shot | `$33D3` |
| Player death | `$344F` |
| Robot explosion | `$34A0` |
| Robot shot | `$34FD` |
| Extra life | `$354E` |

A rising period inside a loop is a shell climbing in pitch. A timer fed from the shift register is an explosion. The extra-life tune is three channels loaded with intervals and then walked. The bytecode is the original data, so the contours are the ones the cabinet played.

## In this repo

`Audio` is the port: `BerzerkAudio`, `S14001A`, `ExidySound`, and `BerzerkSoundScript`. `TestHarness` is a listener. It renders 44.1 kHz mono through a MonoGame dynamic sound buffer and, after each phrase or effect finishes, picks the next one at random. Phrases and effects are shuffled without an immediate repeat.

```bash
dotnet run --project TestHarness
```

The harness runs until you stop it. Speech lines are printed as the S14001A goes busy. Effects are printed as `[FX]` when the script starts.
