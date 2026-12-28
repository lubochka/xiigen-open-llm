# Actual addresses of one lesson after canonicalisation of the key

Row 64 of the transfer queue, work identifier FIX-P60.
The first address is taken canonicalised, as in the live code.

## lesson «check red file» -> «проверь красный файл» (check the red file)
- distinct addresses (m): 2
- canonical key of the lesson: SVO
- prefix address: SVO
- structural address: SVO|NOUN|NOUN|NOUN

## lesson «check blue file» -> «проверь синий файл» (check the blue file)
- distinct addresses (m): 2
- canonical key of the lesson: SVO
- prefix address: SVO
- structural address: SVO|NOUN|NOUN|NOUN

## lesson «check green file» -> «проверь зелёный файл» (check the green file)
- distinct addresses (m): 2
- canonical key of the lesson: SVO
- prefix address: SVO
- structural address: SVO|NOUN|NOUN|NOUN

## lesson «check yellow file» -> «проверь жёлтый файл» (check the yellow file)
- distinct addresses (m): 2
- canonical key of the lesson: SVO
- prefix address: SVO
- structural address: SVO|NOUN|NOUN|NOUN

Result, first quantity: distinct addresses over the whole panel: 2.
All 4 lessons of the panel fall into the same addresses: SVO, SVO|NOUN|NOUN|NOUN.

Result, second quantity: the sum of m over 4 lessons is 8. This is the number of RECORDS after removing identical addresses within a lesson, not the number of distinct addresses.

The card's expectation "twelve into eight" is set through m=2 per lesson, that is, 8 records, and in terms of records it is reproduced. This expectation does not apply to the number of distinct addresses.

Why this changes the reachability of the late lesson. The addresses coincide not only
within a lesson but also between lessons: the whole panel lies in 2 cells of nearest-neighbour memory.
This means the lessons do not each sit in a cell of their own, but compete for the same
places in the nearest-neighbour output. As long as one lesson occupies two
places in the common cell instead of one, there are not enough places for all lessons, and the late lesson does not
get into the output. Removing identical addresses within a lesson frees these places:
that is precisely why the late lesson becomes reachable.
