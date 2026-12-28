# Observed values of the run: a confirmation to a foreign machine is rejected, the owner learns

two translation machines were prepared INDEPENDENTLY and identically, the topic is one and the same
the output was shown by the owner machine; the confirmation was first presented to the FOREIGN machine
this is the same session: one application point for both machines

request: Anna did not open the window
topic: general
state version of the owner before the lesson: 2
state version of the foreign machine before the lesson: 2
the versions are equal, so the non-strict version comparison in the receiving place would not have stopped the foreign machine: yes

shown answer of the owner: «Анна не открыла дверь» (Anna did not open the door)
answer of the foreign machine before the lesson: «Анна не открыла дверь» (Anna did not open the door)
both machines answered identically: yes

## arm one: the confirmation is presented to the foreign machine
refusal code: ORDINARY_CONFIRMATION_RECEIVER_IS_NOT_THE_ISSUING_MACHINE
refusal text: «Подтверждение записи 'q22app-04-подтверждение-чужой' предъявлено не тому переводчику: ответ выдачи 'выдача-владельца' показал ДРУГОЙ экземпляр машины перевода (адрес урока той выдачи 'executor-en_ru@general', версия получателя при выдаче 2), а подтверждение предъявлено машине с текущей версией состояния 2. Урок ушёл бы в память чужого переводчика, а владелец показанного ответа остался бы с прежней ошибкой, поэтому записи не делалось.» (the confirmation of the record 'q22app-04-confirmation-foreign' was presented to the wrong translator: the answer of the output 'owner-output' was shown by ANOTHER instance of the translation machine, with the lesson address of that output 'executor-en_ru@general' and the recipient version 2 at output time, while the confirmation was presented to a machine with the current state version 2; the lesson would have gone into the memory of a foreign translator, and the owner of the shown answer would have kept the former error, so no write was made)
answer of the foreign machine after the refusal: «Анна не открыла дверь» (Anna did not open the door)
the foreign machine did not learn: yes
state version of the foreign machine after the refusal: 2
no new version was published for the foreign machine: yes

## arm two: the same confirmation is presented to the owner of the output
answer of the owner after the lesson: «Анна не открыла окно» (Anna did not open the window)
the owner got the right object, and the foreign one went away: yes
the owner's negation is preserved: yes
state version of the owner after the lesson: 3
answer of the foreign machine after the owner's lesson: «Анна не открыла дверь» (Anna did not open the door)
the foreign machine kept the former object: yes

the object is checked BY MEANING: the window is there, the door is not, the negation is in place; a verbatim
string is not required, because the correct answer can be said with a different word order

preparation trainings in this case: 8 initial lessons for each of the two machines
trainings of the corrected candidate in this case: 1, and only for the owner of the output

what this case proves: a confirmation presented to another instance of the translation
machine is rejected BEFORE any write, while the owner of the shown answer really learns after the same
confirmation
what it does NOT prove: the authenticity of the output identifier, a single delivery of one
lesson identifier, and the non-strict version comparison in the receiving place of the translation assembly
