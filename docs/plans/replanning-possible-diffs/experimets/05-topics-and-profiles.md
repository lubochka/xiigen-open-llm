# Training topics and check profiles

18 October 2026. This is a dictionary of the applied profiles, not a statement about the number of domains or units. [The current definition of a domain](../../../skills/human-communication-GLOSSARY.md): the subject topic on which the unit is trained.

The code D is kept for stable links. One profile sets a task and a distinguishing example; several profiles may belong to one topic. The recipient and the mechanism are set by each card separately. If a router is trained, its topic is orchestration, even when the input asks for translation or documentation. The table below describes the topic of the final task, not automatically the topic of each internal component. A component experiment without training does not create a new domain.

| Profile | Topic of the final task | Task / language / direction |
|---|---|---|
| D10 | Programming language | TypeScript/Angular: semantics of operators and the lifecycle, a conditional profile |
| D13 | Interface development: structure and layout of elements | Figma→HTML/CSS: structure and layout of elements, a conditional profile |
| D14 | Symbolic notation of formulas: a trainable link of the left and right part; a broader command of mathematics is not claimed | Completion of an expression from the learned links, the order of operands and a refusal on an unknown left part |
| D01 | Documentation | Explanation of the behaviour of a C# method |
| D02 | Programming language | C#: recognition of structure, roles and obligations |
| D03 | Programming language | SQL: the meaning of the query, NULL and the composition of the result |
| D04 | Translation | EN→RU |
| D05 | Translation | RU→EN |
| D06 | Natural language: grammar and morphology; the concrete language is set by the material of the chosen source | Tagging of parts of speech, morphological features and relations; the language is recorded for the concrete material |
| D07 | Orchestration | The choice of the intent and of the route of processing a request |
| D08 | Orchestration | The order of actions and the analysis of the result of the Unit/Flow flow |
| D09 | The subject topic of the source documents is not established; in the conditional example, facts about the status of the Cedar project | An answer from the sources with a date and confirmation; GraphRAG is a possible mechanism, not a topic |
| D11a | Translation | HE→EN, a conditional profile |
| D11b | Translation | EN→HE, a conditional profile |
| D12a | Translation | ES→EN, a conditional profile |
| D12b | Translation | EN→ES, a conditional profile |

## Ground and boundaries

The profiles keep the distinguishing tasks of the former [protocols](../85-domain-protocols.md), but correct the mixing of topics, directions and mechanisms in their names. The six translation directions belong to the topic of translation. C#/SQL/TypeScript refine the programming material; the documentation of the same C# method remains a separate task of the documentation topic. POS and morphological features are used as tasks of language study, and are not counted as new domains by the name of the feature.

For D09 the subject is determined by the documents. The conditional Cedar is an example of a check of contradicting facts; it does not claim that the product is trained on the topic of project management. For D13 the structure and the layout of the interface are studied; Figma is the input format, HTML/CSS is the representation of the result. For D14 the subject of the examples is the link of the parts of symbolic expressions; the historical exact recall does not prove the solution of new mathematical tasks.

An unconfirmed consumer is marked by a condition of availability, not by the inapplicability of the topic. Structural inapplicability means that the chosen path does not use the concrete mechanism. For example, a label-only memory does not execute a token-level backward; this does not forbid a separate generator in the same topic to use it.
