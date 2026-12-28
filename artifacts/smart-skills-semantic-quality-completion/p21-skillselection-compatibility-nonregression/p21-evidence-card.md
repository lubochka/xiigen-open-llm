# P21 evidence card

P21 checks not promotion but the possibility to compare two SkillSelection checkpoints honestly.

What is proven:
- the existing common checkpoint and the P17E candidate checkpoint are loaded into separate `SkillSelectionMachine`;
- identical P16E-derived scenarios give observable outputs for both models;
- production code and `models/skill-selection/skill-selection-v1` were not changed.

What is NOT proven:
- source-disjoint runtime eval for promotion;
- semantic quality;
- the readiness of P17E to replace the common model;
- live extension/runtime readiness.

Conclusion: promotion is forbidden until a separate source-disjoint runtime gate and compatibility with the common skill vocabulary.
