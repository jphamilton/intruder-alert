# Berzerk Audio

> **INTRUDER ALERT! INTRUDER ALERT!**

If you spent any time in an arcade in the early '80s, you can probably hear those words in your head right now.

Released by Stern Electronics in 1980 and designed and programmed by Alan McNeil, *Berzerk* had a pretty simple premise: shoot robots, don't touch the walls, and get the hell out before Evil Otto shows up. But for me, the really interesting part is the sound. There was something wonderfully unsettling about those robots talking trash in that primitive electronic voice.

This project is a C# recreation of the original Berzerk sound hardware. There are no WAV files or prerecorded sound effects. The speech is generated from the original speech ROM, and the sound effects are synthesized using an emulation of the original hardware and the bytecode from the game ROM.

It's pretty remarkable how much character they managed to squeeze out of so little hardware.

## Give it a listen

```bash
dotnet run --project TestHarness
```

The test harness randomly plays familiar robot phrases and sound effects, varying the pitch of the speech just as the arcade game did. It uses MonoGame for audio playback at 44.1 kHz (mono). You won't hear the same phrase or effect twice in a row, and it keeps going until you stop it.

The console prints each speech line as the S14001A goes busy and identifies sound effects with an `[FX]` prefix.

![Terminal](assets/screenshot.png)

## How it works

Berzerk has two separate sound systems: a TSI S14001A speech synthesizer and an Exidy-derived effects circuit. This project emulates both and combines their output.

## The voice

One of my favorite things about Berzerk is that the robots have a vocabulary of just 29 words. There are no complete sentences stored in the ROM. The game strings individual words together and varies the speech chip’s clock to give the voices some variety.

| Word index | Word |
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

The Z80 sends these indices to the speech hardware. Put a few of them together and you get some of the most recognizable insults in arcade history:

> INTRUDER ALERT. INTRUDER ALERT.
>
> THE HUMANOID MUST NOT ESCAPE.
>
> CHICKEN. FIGHT LIKE A ROBOT.
>
> COINS DETECTED IN POCKET.

The 1982 sequel *Frenzy* uses the same 4 KB speech ROM. For reference, word 18 (`INTRUDER`) has an initial control byte of `0x49` (voiced, not silent, and not the final syllable), which the port checks.

## Two circuits on one board

For anyone interested in hooking this up to a Berzerk emulator, `BerzerkAudio` implements the interface to the sound hardware through Z80 I/O ports `$40`–`$47`.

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

Port `$44` accepts two types of commands, selected by bits 7–6:

| Bits 7–6 | What the lower bits do |
| --- | --- |
| `00` | Speak the word in bits 5–0 |
| `01` | Volume in bits 5–3, clock divisor in bits 2–0 |
| `10`, `11` | Not wired on the VSU-1000 |

Speaking a word takes two writes: one to configure the clock and volume, and another to latch the word and pulse START. The speech chip asserts BUSY until it finishes. `SpeechSequencer` monitors that signal before sending the next word, just as the original game does.

`RenderSamples` combines the two audio sources, scaling the effects output by `0.33` before adding the speech DAC output to reproduce the board’s mixing gain.

## Speech synthesis: S14001A

Interestingly, the Telesensory Systems S14001A was originally developed for reading aids. Stern used it on the VSU-1000 speech board with a 4 KB ROM. Unlike later LPC speech synthesizers, the S14001A uses delta modulation and a parameter stream, giving Berzerk that distinctive raspy voice.

Each word index selects a 12-bit pointer into the ROM. The chip fetches it in two nibbles, then processes a control byte followed by slope data:

| Control bit | Meaning |
| --- | --- |
| 7 | Stop. This syllable is the last one. |
| 6 | Voiced. The slope bits are read as a pitched source. |
| 5 | Silence. The DAC holds while the length counts down. |
| 4–0 | Length and repeat. How long this chunk plays, and how many times. |

The DAC has only a handful of output levels. A small PLA determines whether to add or subtract 0, 1, or 3 based on the current and previous slope values. The implementation also models the chip’s two-phase registers, with phase 2 supplying the state for the next phase 1 and the DAC.

Changing the pitch is simply a matter of changing the clock frequency. The 10 MHz source is divided by 4, then by `(16 - divisor)` and by 8:

```
clock = 2.5 MHz / (16 - divisor) / 8
```

`divisor` is the three bits from port `$44`. A faster clock plays the same speech data more quickly, resulting in a higher-pitched, shorter word. On reset, the port sets the volume to zero and selects the slowest clock, matching the game’s initialization.

## Sound effects: MC6840 and a little bytecode interpreter

The sound effects are just as interesting as the speech. The original hardware uses an MC6840 programmable timer and a 128-bit noise shift register, clocked at one-quarter of the NTSC colorburst frequency:

```
3.579545 MHz / 4
```

The Exidy sound device provides three timer channels, each with a configurable period and a volume from 0–7. Each channel can use either the master clock or the noise generator, and channel 0 can be muted. The noise generator consists of four 32-bit shift registers, providing the noise used in effects such as the robot explosions.

Here’s the particularly cool part: the original game has its own little sound scripting language. Rather than having gameplay code manipulate the timers directly, an NMI handler interprets bytecode stored at ROM addresses `$33D3`–`$35AE`. A routine called `C.LOAD` then copies the values from a page of phantom registers to the actual hardware. The C# port interprets that same bytecode.

The scripts run at the original NMI rate, derived from the video timing: eight NMIs per frame, a 5 MHz pixel clock, and a 320×262 frame.

```
NMI rate = 5_000_000 / (320 * 262) * 8
```

`FXSequencer` advances the script at that rate, executing instructions until it reaches `TICK` or `STOP` and then updating the hardware latches. The supported instructions are:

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

The phantom page sits at `$0800`. Timer control lives at `$0878`, the three periods at `$087B`, and the noise-select plus volume bytes at `$0881`. `C.LOAD` writes the MC6840 in the order the hardware requires: timer 2's control with the reset bit set, then the other controls, then the three period latches, then the four effects-latch bytes. The scripts only ever touch that RAM page. The interpreter throws an exception if a script attempts to access memory outside that page.

The five effects, and the ROM address each one starts at:

| Effect | Entry |
| --- | --- |
| Player shot | `$33D3` |
| Player death | `$344F` |
| Robot explosion | `$34A0` |
| Robot shot | `$34FD` |
| Extra life | `$354E` |

With a few timer adjustments inside a loop, the game can produce a pitch sweep. Feed a timer from the noise generator and you have the basis of an explosion. The extra-life jingle uses all three channels to play a sequence of musical intervals.

None of these effects had to be recreated by ear. The original bytecode does the work, which is probably my favorite part of this whole project.

## Project structure

| Component | Responsibility |
| --- | --- |
| `Audio/BerzerkAudio` | Board I/O and audio mixing |
| `Audio/S14001A` | Speech synthesis and ROM decoding |
| `Audio/ExidySound` | Timer channels and noise generation |
| `Audio/BerzerkSoundScript` | Original sound effect bytecode and sequencing |
| `TestHarness` | Standalone MonoGame audio demonstration |

There is no gameplay implementation here. Just a little piece of 1980 arcade hardware brought back to life in C#.

*CHICKEN. FIGHT LIKE A ROBOT.*
