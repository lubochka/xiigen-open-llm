# RAG-TR-001 — Translation pairs that require a repeated marking

The source: [llm mvp/«обучение языку» (language training)/1st game/curated_ru.py](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py), branch `llm_plan3`, commit `66cd68b247ad9d92570b37594fcb2cb5eb33a6cc`. Git blob `0681b0b41014adfbf586eb3f037f8cb698c89e06`.

## What the source confirms

In the old curated set part of the answers is marked as wrong without a sufficient condition: the admissible «Пошли мне файл» ("Send me the file"), the admissible «Это не имеет значения» ("It does not matter"), the possible «They call me Anna». For director «режиссёр» ("film or stage director") is chosen, although cinema/theatre is not given in the learner input. These observations belong only to the cited lines. The whole set is not declared wrong.

## How to use

This is a source for checking quality and constructing counterexamples and not a ready gold marking. Do not import ok/bad automatically. For director a new example must explicitly set cinema or managing an organization; for admissible synonyms the preference is rejected until a meaningful criterion is set in the request. Such a criterion must not be placed only in the rationale: the student will not see it. The source is saved without changes; a new version of the pair receives its own ID, derived_from and a common origin family.

Status: evidence-only; a subject check is necessary. This is not a measurement of training.

## The read fragment L21–L22

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L21-L22)

```python
{"dir":"EN_RU","src":"The director is very talented.","ok":"Режиссёр очень талантливый.","bad":"Директор очень талантливый.","type":"false_friend",
 "why":"В кино и театре — «режиссёр». «Директор» — руководитель организации. Ложный друг."},
```

## The read fragment L29–L30

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L29-L30)

```python
{"dir":"EN_RU","src":"Send me the file.","ok":"Пришли мне файл.","bad":"Пошли мне файл.","type":"grammar_error",
 "why":"«Пришли» — верно. «Пошли» в разговорной речи звучит грубо и значит другое."},
```

## The read fragment L35–L36

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L35-L36)

```python
{"dir":"EN_RU","src":"It doesn't matter.","ok":"Неважно.","bad":"Это не имеет значения.","type":"wrong_register",
 "why":"«Неважно» — живой разговорный вариант. «Не имеет значения» — формальная, письменная фраза."},
```

## The read fragment L54–L55

[The original](https://github.com/lubochka/xiigen-planning/blob/66cd68b247ad9d92570b37594fcb2cb5eb33a6cc/llm%20mvp/%D0%BE%D0%B1%D1%83%D1%87%D0%B5%D0%BD%D0%B8%D0%B5%20%D1%8F%D0%B7%D1%8B%D0%BA%D1%83/1st%20game/curated_ru.py#L54-L55)

```python
{"dir":"RU_EN","src":"Меня зовут Анна.","ok":"My name is Anna.","bad":"They call me Anna.","type":"literal_translation",
 "why":"«They call me» звучит неестественно. Идиоматичный английский — «My name is Anna»."},
```

