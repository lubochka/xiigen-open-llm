# The cost of writing a lesson by the translation executor unit

Transfer queue row 41, work identifier FIX-JO.

- lessons in the window: 16
- allocated over the window, bytes: 49384
- allocated per lesson, bytes: 3086
- pairs in the neighbour memory after training: 48
- wide limit per lesson, bytes: 25000
- loaded library: C:\Projects\llm_mvp_core\Tests\bin\Release\net9.0\27.TranslationDomain.dll
- module number of the library: 1a6c840c-1e0c-458b-8539-0d1ad87a4c5e

The number was taken from one run and is not declared a stable percentage.
The limit is deliberately wide: it catches a return to creating parse
settings for every lesson, not the spread of the environment.
