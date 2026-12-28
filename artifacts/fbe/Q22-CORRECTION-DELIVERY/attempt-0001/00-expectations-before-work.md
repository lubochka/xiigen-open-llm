# Expectations before the work — delivery of a training correction of the ordinary flow to the translator

Recorded BEFORE the checks were written and before the first run, so that the expectations could not
be tailored to what comes out.

## What exactly is being done

One product receiving place is made: it takes the simple values of the ordinary flow record
(the source request, the internal answer actually issued, the external verified
answer, the signal kind, the area, the topic, the direction, the lesson identifier, the origin
of the verification) and delivers the correction to the assigned translation unit through the already existing
adapter of a confirmed correction.

Product file: `27.TranslationDomain/TranslationOrdinaryFlowCorrectionIntake.cs`.
Class: `TranslationOrdinaryFlowCorrectionIntake`, method `AcceptAsync`.

## What is expected from the three new checks

1. **An ordinary delivery changes the answer, and only in a targeted way.**
   Expectation: before the delivery the product answers the line "Anna did not open the window" NOT with
   «Анна не открыла окно» (Anna did not open the window); after the delivery it answers exactly «Анна не открыла окно»; the second
   corrected line "Boris did not open the door" is still NOT equal to «Борис не открыл дверь» (Boris did not open the door);
   all eight training lines are read correctly, as before the delivery.
   Assumed result: green after the receiving place is connected. On the unchanged
   product the check would not have compiled at all, because the class does not exist yet.

2. **An arbiter's refusal does not become a lesson.**
   Expectation: the receiving place refuses with the named code
   `FEEDBACK_SIGNAL_IS_ARBITER_REJECTION`; the answer of the ordinary path to the first corrected
   line did not change by a single character; the retention of the eight training lines did not change.

3. **A substitution of the rejected side is rejected before the write.**
   Expectation: the receiving place passes the value to the adapter, and the adapter's refusal code
   `REJECTED_ANSWER_SUBSTITUTED_BY_SOURCE` comes out; the answer of the ordinary path did not
   change.

## What is expected from the experiment with an in-bounds deliberate corruption

Corruption: in the product receiving place, in place of the rejected side, the
adapted text of the ordinary flow ("Adapted external answer for …") is substituted instead of the
actually issued answer. This is a corruption IN BOUNDS: nothing fails, but the
wrong rejected side gets into the lesson.

Expectation: the third check will turn red with a VALUE COMPARISON (a refusal was expected, a
success came), because substituting the adapted text removes the triggering of the source-substitution
admission check. If the first check stays green in the process, a second
in-bounds corruption is needed that proves addressing: delivery into a unit of another direction
(hard-coded `RU_EN` instead of the one named by the calling side). Then the first check must
turn red with a value comparison: the answer after the delivery stayed as before instead of
«Анна не открыла окно» (Anna did not open the window).

## What this slice knowingly does NOT prove

* The large contract of output and verification receipts (a stable output key, a verification
  receipt, idempotency of a repeated delivery of one identifier) is not started.
* No automatic connection of the pair producer on the side of the agent algorithms with the domain
  recipient is created: the calling side still decides by itself.
* Saving and loading a state snapshot after such a delivery is not checked here.
* Generalisation on held-out data is not measured: the corrected line after the delivery
  becomes a training line.
