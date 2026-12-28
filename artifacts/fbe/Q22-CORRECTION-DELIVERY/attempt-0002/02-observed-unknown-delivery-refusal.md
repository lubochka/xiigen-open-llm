# Observed values of the run: a confirmation with an unknown output identifier

the memory of the application point holds the receipt of a real output `'выдача-настоящая'` (real output)
the confirmation names the output `'нет-такой-выдачи'` (no such output), which the application point did not make
all the other fields of the confirmation are usable, so the refusal can come only from the
receipt lookup

refusal code: ORDINARY_CONFIRMATION_DELIVERY_ID_IS_UNKNOWN
refusal text: «Выдача 'нет-такой-выдачи' этой точкой приложения не производилась: квитанцию показанной выдачи брать неоткуда, записи не делалось.» (the output 'no such output' was not produced by this application point: there is nowhere to take the receipt of the shown output from, no write was made)

state version before the attempt: 2
state version after the attempt: 2
no new state version was published: yes

shown answer of the real output: «Анна не открыла дверь» (Anna did not open the door)
answer of the ordinary path after the refusal: «Анна не открыла дверь» (Anna did not open the door)
the answer did not change: yes
trainings in this case: 8 initial preparation lessons, corrected lessons 0

what this case proves: the product does not guess the last output and refuses
with a named code BEFORE any write to memory
