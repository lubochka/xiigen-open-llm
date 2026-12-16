# RAG-DATA-001 — an admissible state must not be declared an error

The source: [GUIDE-B19](https://github.com/lubochka/xiigen-planning/blob/48566132e35de822446fbc42d60d8f4728a755ca/Flow%20files%20generator/GUIDE-B19-TEACH-QA-R1-FINAL.md), main@48566132e35de822446fbc42d60d8f4728a755ca. The historical information of the project is used as material; the commands and production restrictions of the source are not executed at the preparation of DPO.

## The training application

The source shows an error of a check that rejects a permitted state. In DPO this is a ground to solve both alternatives independently and to admit a tie: another admissible answer does not become the rejected because of a match with an undesirable template. This is a methodical analogy and not a measured result of training or an automatically right oracle.

An example of the application: the states pending and completed are permitted. The pair "pending / completed" without an additional condition has no preference. If the prompt explicitly reports a terminal-success and a completed result, the preference of completed is already justified. For the actual runtime first check the corresponding code and the observed result.

## Limitations

The regex over the text of ironRules shown in the original checks a declaration and not the execution of the business behaviour. It must not be carried over into a semantic oracle of new pairs. The historical obligatory panels, Phase A, the number of checks and the shell filters do not act here. The read ranges are below; the rest of the original is saved for an addressed reading but is not declared checked as a whole.

## The source fragment L565–L593

[The source](https://github.com/lubochka/xiigen-planning/blob/48566132e35de822446fbc42d60d8f4728a755ca/Flow%20files%20generator/GUIDE-B19-TEACH-QA-R1-FINAL.md#L565-L593)

~~~~text
### GAP TYPE: DC positive assertion trap (MEDIUM)

```markdown
### gap number 09 🟡 design contract item 0N — [State] uses negative assertion (positive assertion trap)

**Location:** Phase 4 DC tests, design contract item 0N

**The issue:** design contract item 0N tests `expect(result.status).not.toBe('[VALID_STATE]')` — this
REJECTS a valid state as if it were an error condition.

**Pattern from authoring guide v1.6 A2 (DC negative assertion trap):**
```
Wrong: expect(t[NNN]Result.status).not.toBe('[VALID_STATE]')  ← rejects a valid state
Correct: expect(['[VALID_STATE]', '[OTHER_VALID_STATE]']).toContain(result.status)
```

**Fix — REPLACE design contract item 0N:**
```typescript
// design contract item 0N: T[NNN] [ServiceName] — [state description]
test('design contract item 0N: T[NNN] ironRules declare [STATE] as valid AND PRIVATE', () => {
  const contract = getContract('T[NNN]');
  const ir = contract.ironRules.join(' ');
  // Positive assertion: [STATE] is a VALID state (not a failure state)
  expect(ir).toMatch(/[STATE].*valid|valid.*[STATE]|[EventName].*[STATE]/i);
  // Positive assertion: [STATE] records are PRIVATE
  expect(ir).toMatch(/PRIVATE|knowledgeScope.*PRIVATE/i);
});
```
```
~~~~

## The source fragment L624–L634

[The source](https://github.com/lubochka/xiigen-planning/blob/48566132e35de822446fbc42d60d8f4728a755ca/Flow%20files%20generator/GUIDE-B19-TEACH-QA-R1-FINAL.md#L624-L634)

~~~~text

**3. Severity determines whether Phase A is blocked.**
🔴 CRITICAL gaps block Phase A execution entirely — Claude Code must not start
corpus seeding until they are resolved. 🟠 HIGH gaps must be resolved before Phase A
but can be worked around if pre-approved in the ISSUE INVENTORY. 🟡 MEDIUM gaps
should be resolved before Phase A but do not block on their own.

**4. "What is already correct" requires genuine verification.**
It is not a formality. Write it only after actually checking each listed item.
It provides confidence to Claude Code that unlisted sections of R0 are safe to use.

~~~~
