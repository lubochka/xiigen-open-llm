# What exactly the Xiigen experiments improved and why it works

Date of the analysis: 23 October 2026. [Navigation](README.md) · [Formulas of the book](BOOK-FORMULAS.md) · [Index of documents](SOURCE-INDEX.md) · [Search and the next pass](RETRIEVAL.md).

## The main result of the analysis

In the saved experiments there are several different ways to obtain benefit: to keep the needed features in a training example, to reuse learned parts of an answer, to choose an entry from memory correctly, to keep the history of the optimizer and to perform the same arithmetic more cheaply. Each of these mechanisms acts in its own part of the system. Therefore explaining all results by one change of "the matrix of probabilities" would be inaccurate.

Below, for each mechanism the usual arrangement, the change, the result and simple mathematics are analysed. **The numbers are taken from the saved experiments; the formulas of the book explain the arrangement and the conditions under which the mechanism can help.** Formulas derived independently from the algorithm are labelled separately. No new training was done in this pass.

The snapshot of the sources and results: `llm_mvp_core@916c93cc96a674fd65d82b382c5277532fc5b717`. The book: `xiigen-planning@d80d25515ba7e475a1cd9111d3f012e9b3805bee`; its published index covers PDF 1–600. For this explanation the needed sections were checked directly, not all 600 pages read anew. The register distinguishes read texts, primary results, Git LFS pointers and documents included only for navigation.

<a id="pipeline"></a>
## 1. Where in the system a change can be made at all

In the ordinary neural path the tokenizer splits the text into elements and assigns them numbers. The embedding table turns the numbers into numerical vectors. The Transformer layers mix information between positions, and the output matrix turns the last representation into scores of possible next tokens. Softmax makes probabilities from the scores. In training the error goes back along this chain, and the optimizer changes the permitted coefficients. This corresponds to the definitions of embedding, attention and the output gradient in the book: [B01–B03](BOOK-FORMULAS.md#b01).

The project also has paths where the answer is obtained from structural features and a memory of examples. They can choose a route, a translation, a pattern or a ready plan. These operations must be traced to the concrete consumer of the answer.

```mermaid
flowchart TD
    I["Input text"] --> T["Tokenization"]
    T --> E["Token vectors and positions"]
    E --> A["Attention and the other layers"]
    A --> P["Output scores and softmax"]
    P --> N["The next token"]
    I --> F["Parts of speech, AST or query features"]
    F --> K["Memory of examples and comparison"]
    K --> R["Route, pattern or parts of translation"]
    R --> C["Assembly of the domain answer"]
```

This is a map of two families of mechanisms, not a claim that each experiment performed both branches.

| Stage | What is stored or computed there | Examples from the analysed experiments |
|---|---|---|
| Tokenizer training | The vocabulary and the BPE merge rules | BW01, BR01 |
| Representation of a training example | Parts of speech, neighbourhood, types of AST nodes, the semantic scope of a method | T-TRAIN-CONTEXT-01, E25, MKSC01 |
| The right training label | Which advice or class must be the target | NG01, N-KU-01, FILE-STATIC-RECEIVER-01 |
| Writing and retention of memory | Examples, phrase correspondences, route features | P125, RETENTION-M1-01, KH-EXT-01 |
| Reading the memory | Admissible candidates, distance, normalization of the query | E18, E22, E23, IDENTITY-M1-01, KR01 |
| Order and assembly of the answer | Applying a scheme to words or familiar parts | E27, the translation composition of P125 |
| Trainable neural weights | Coefficients of small networks or LoRA corrections | E48; RP01 and MC01 use other, explicitly named models |
| The optimizer and continuation | The history of gradients, the step number, a saved start | MC01, PARENT-ADOPTION-01 |
| Internal arithmetic | Matrix multiplication, permutation of axes, normalization, softmax | GRADB, AT01, RD01, MB01, SEXP01 |

### Three different objects that are easy to call one "matrix"

**Weight matrices**, for example \(W_Q,W_K,W_V\). These are coefficients that define the transformation of features.

**The attention matrix** is computed for a given input:

\[
Q=XW_Q,\quad K=XW_K,\quad V=XW_V,
\qquad A=\operatorname{softmax}_{row}\!\left(\frac{QK^\top}{\sqrt{d_k}}\right),
\qquad Y=AV.
\]

The element \(A_{ij}\) shows how much information position \(i\) takes from position \(j\). These are formulas of the book, chapter 2, printed pages 31, 33 and 38 / PDF 67, 69 and 74. [The exact source and explanation](BOOK-FORMULAS.md#b02).

**The output probabilities** answer another question: which token to output:

\[
p=\operatorname{softmax}(hW_{out}+b).
\]

Here \(h\) is the representation obtained by the model. In the book the same output construction is used in §9.3 and Theorem 9.5. A KNN memory with examples is neither \(A\) nor \(W_{out}\). If the KNN features were improved, it must not automatically be said that these neural matrices were trained.

<a id="context"></a>
## 2. The meaning of a word: keep the context before choosing the translation

### How the ordinary comparison is arranged

A dictionary can have several translations of one word. If only the word itself is kept when the lessons are written, both entries look the same. With an equal distance the choice is determined by priority or by the order of storage.

### What was done in T-TRAIN-CONTEXT-01

In both variants two lessons for `book` were written. In the first the context was empty. In the second the parts of speech of the neighbours were saved together with the translation:

- «книга» (a book): a determiner on the left, a verb on the right;
- «бронировать» (to book): a pronoun on the left, a noun on the right.

The reader of the dictionary and its code did not change. What changed was **the composition of the information that was written into the trainable memory**. Before the lessons both variants gave 0/4. After them the variant without context gave **2/4**, the variant with context **4/4**. Two questions had the same input, therefore separately it is correct to say **1/3 → 3/3 on unique inputs**. The parts of speech in the experiment are given in advance; a full parse of sentences was not checked. [Primary report][ttrain].

### Simple mathematics of exactly this code

The reader chooses the entry with the smallest sum of penalties for the left and the right context. If on a non-empty side there is at least one common POS tag, it adds 0; if there are no common tags, 1.5. Empty contexts have separate penalties. On the checked inputs the right entry with context gets the distance 0, the wrong one 3. With an empty context both entries get 2, and «книга» (a book) remains first. This is a notation of the algorithm `ContextDistance`, not a formula of a neural gradient. [Code][context-code].

The general cause can be expressed even more simply:

\[
\phi(x_1)=\phi(x_2)\quad\Longrightarrow\quad f(\phi(x_1))=f(\phi(x_2))
\]

for one and the same deterministic reader \(f\). If the representation \(\phi\) hid a difference, the reader cannot use it. Adding the context makes the needed difference visible. This is our logical consequence; the book gives a close rigorous setting of the loss of information about order in Proposition 5.15, with its own conditions. [B06](BOOK-FORMULAS.md#b06).

**What is shown:** two meanings of a concrete word became distinguishable after two lessons. The BPE tokenizer, the attention matrix and LoRA were not changed here. From this experiment there does not follow training on grammatical gender or a proof that a concrete product calling code already loses the context.

<a id="pos"></a>
## 3. The structure of a sentence: compare neighbouring parts of speech

In E25 the original simple variant chose a scheme by limited features of the start of the sequence. The improved classifier kept the training sequences of parts of speech and for a new input looked for the three nearest examples. Proximity was counted by **pairs of neighbouring parts of speech**, then the most frequent label among the three neighbours won. The result of the chosen saved launch: **11/32 → 28/32**. [Result][e25-raw] · [Code of the classifier][pattern-code].

For example, two different phrases can have one structure "noun → verb → noun". The concrete words differ, but part of the task about order is common to them. Here the system reuses a scheme by features, rather than learning each full phrase by a separate neural correction.

The formula from the code is the Jaccard coefficient:

\[
J(F_1,F_2)=\frac{|F_1\cap F_2|}{|F_1\cup F_2|},\qquad d=1-J.
\]

\(F_1,F_2\) are sets of neighbouring POS pairs. On top is the number of common pairs, below the number of all different pairs. The larger the common structure, the closer the examples. After the choice of the neighbours an ordinary vote over the labels is applied. The code in use has a separate handling of empty sets.

**Why this is mathematically reasonable:** part of the local order is kept in the features. In the book Proposition 5.15 explains why a lost order cannot be restored by training weights alone in an architecture that does not distinguish it. This supports the necessity to keep the information. E25 measured the benefit of the whole combination of the representation, the memory of examples and the choice rule; the separate contribution of the POS bigrams is not isolated by this comparison. [B04 and B06](BOOK-FORMULAS.md#b04).

**Boundary:** these are synthetic templates. A set of bigrams does not store the whole order, the multiplicity, the gender or all semantic roles. In the late PQ01, on a panel of the same family, 26 exact training repeats were separately found among 32 exam rows. In this repeated analysis the whole gain fell on familiar sequences: **9/26 → 26/26**; on the six new ones it stayed **2/6 → 2/6**. Therefore 28/32 must not be presented as quality on independently new families of sentences. PQ01 at the same time showed another useful effect: building the set of the query once instead of assembling it repeatedly gives **41% fewer memory allocations**, with the same answers. [PQ01][pq01].

<a id="translation"></a>
## 4. Translation of new combinations: learn the parts and use them together

### Where the change was

In P125 the existing translation unit `ExecutorUnit` was studied. A lesson contained a full example of translation and **already given correspondences of parts**, `phrase_mappings`. These correspondences were material of the teacher. The experiment did not show that the student itself found the alignment of the parts in two sentences.

After eight lessons the empty memory started to answer correctly **19 of 24** tasks: eight training, three close and eight new combinations of familiar parts. In a separate comparison of the loader one variant passed the full translation, but lost `phrase_mappings`; the other passed them too. With the same eight lessons this gave **11/24 → 19/24**, and on the new combinations **0/8 → 8/8**. This is an especially clear causal check: the needed parts of the lesson started to reach the trainable memory. [P125][p125] · [Comparison of the loader][ingress].

### How it works inside

In the viewed body of `ExecutorUnit` the order of reading is this: an exact match of the source phrase → assembly by phrase correspondences → assembly by dictionary correspondences → KNN search → fallback paths. The old comment before this block describes the order inaccurately; the RAG gives the executed code. In P125 the WordMaps table remained empty; the positive composition went through phrase correspondences. [Code][translation-code].

A brief mathematical notation of this algorithm:

\[
T(u_1,\ldots,u_k)=g\bigl(m(u_1),\ldots,m(u_k)\bigr).
\]

\(m\) are the learned correspondences of parts, \(g\) is the way of assembling them. This is our notation of the observed algorithm. If the needed parts are known and the assembly rules fit, the system can obtain a new combination without a separate lesson for the whole phrase. The book does not contain a theorem about the correctness of the concrete Xiigen translator; [B03](BOOK-FORMULAS.md#b03) explains a similar principle of shared use of features for gradient training, but this translation experiment updated a memory.

**An essential boundary:** unknown parts were sometimes skipped. A real example from the experiment: `do not delete the file` turned into `удали файл` ("delete the file"). The question `did you delete the file` also turned into a command. In the causal comparison of the loader the number of wrongly accepted answers grew from 1 to 3. Consequently, a correct assembly of familiar parts still requires preserving the negation, the question and the links between the parts. [Edge answers of P125][p125].

A separate P25 restored the saved memory and reproduced all 24 outputs, keeping the quality of 19/24. This is a confirmation of the preservation of the acquired state at a restart. [P25][p25].

<a id="structure"></a>
## 5. Code and domain functions: give the comparison the right object and the right label

### Structural features of code

In the structural KNN experiments code was turned into features of the syntax tree: the node type, the parent, the depth, the position among the neighbours and other explicitly stated coordinates. Variable names can change, while the construction "a loop with a condition" stays similar. Then one example can help on other code with the same structure.

The mathematics here is the same as in any search by features: \(\phi(code)\) are compared, not the source lines. But the quality depends on what \(\phi\) kept. The late E09 contains positive results, but part of the old comparisons counted the baseline on all positions and KNN only on the first 500. In the documents this is analysed separately; a strong percentage from such a comparison must not be passed off as a clean effect of the features. [Analysis of E09][e09-study].

### Correcting what is taught

MKSC01 changed **the target description of the next method**. Before, a nested local function or lambda could attribute its own type of behaviour to the outer method. In the experiment the target features were built over the scope of the outer method, without descending into such functions. The input features of the query, the Jaccard distance and the number of neighbours were kept. After training there were **4/4 right answers instead of 2/4**, on the target cases **2/2 instead of 0/2**, the two outer controls were preserved. In raw the two target answers were already correct before training; the table typo of the report "0/2 before" must not be carried over into a new analysis. [MKSC01][mksc] · [Original data A][mksc-a] · [Original data B][mksc-b].

NG01 corrected another source of a false label: a numerical check of the form `int is > ...` was counted as if it protected an access to an object from `null`. After the labelling was refined there were **12/12 right training labels instead of 9/12**, the target answer was corrected, three controls were preserved. What changed was the teacher's labelling, not the distance formula or LoRA. [NG01][ng01].

Why this matters mathematically is also visible from the formula of the book:

\[
\nabla_W\ell=x^\top(p-t).
\]

\(t\) is the right target. If it is wrong, even a correctly computed gradient directs the training towards a wrong target. In KNN, instead of a gradient, a wrong label is stored next to the example and then takes part in the vote. These are two different ways of spreading a labelling error. The formula of the neural case is Theorem 9.5, printed 282 / PDF318. [B03](BOOK-FORMULAS.md#b03).

From this it does not follow that any addition of features is useful. In N-KU-01 the correction of the do-while label removed three false advices to add a loop, but worsened the single case where a loop was really required: the majority of the labels changed, while the input features still distinguished these cases badly. This is a useful partial result with a concrete loss. [Register of candidates][required].

<a id="selection"></a>
## 6. The choice of a route, a data set and a pattern

### A route by the features of the task

In the positive E18 a simple rule by keywords and KNN by labelled predicates of the query were compared. On the chosen saved launch the result is **33/40 → 38/40**. The system learned to choose the subject class: a question about code, a bug fix, a code change, orchestration or architecture. What improved was the choice of the route, not the free generation of a solution. [E18][e18-raw] · [Tracing the consumers][e18-study].

For such a KNN one can write:

\[
\hat y(x)=\arg\max_c\sum_{i\in N_k(\phi(x))}\mathbf1[y_i=c].
\]

From the lessons nearest by features the most frequent class is chosen. This is a formula of the voting algorithm; the book itself does not prove the superiority of this set of predicates. Benefit is possible when proximity in the features really corresponds to proximity of the task.

The late E22 applied a similar idea to the choice of **several data sets**. The class-averaged F1 grew **0.4709 → 0.5646** against choosing the three most frequent sets. But TypeScript and Tests in this launch had F1=0. This is a measured overall gain with failures of individual classes, not an equal mastery of all topics. The panels of E18/E22 are built from synthetic predicates and given labelling rules; understanding of an arbitrary real project was not measured here. [E22][e22-raw].

For E24 it is important to keep the late positive result, even if an earlier analysis considered the experiment unsuccessful: on 7 May the noise indicator fell **0.4121 → 0.125**, the attribution was **12/16**. But the KNN trained in the runner was not passed to the router that is really called. Besides, the noise indicator depended on the length of the result and could reward a truncated answer. Therefore this is a result of a concrete processing and metric; a causal improvement due to the trained KNN is not established here. [Late E24][e24-raw] · [Executed runner][e24-code].

E40V2 gave **14/21 → 21/21** on the choice of the trust level. This is a synthetic task of repeated, labelled-in-advance templates of sources. KNN by seven features of the source (whether it is internal, whether there are CI and tests, how long ago it was updated, popularity, official documentation and a match of the subject area) reproduces the levels HIGH/MEDIUM/LOW. This does not prove an assessment of the truth of an arbitrary answer. [Result of E40V2][e40-raw] · [Data generator and features][e40-code].

### A pattern by the features that relate to it

E23 filtered the features down to the vocabulary of the available patterns and chose the pattern nearest by Jaccard. In the saved panel the match with the expected pattern grew **6/56 → 56/56**. The comparison was a random choice of a pattern; the expected description was built from the same predicates. Therefore the experiment checks a concrete way of choosing among known patterns. [E23][e23-raw] · [Code][e23-code].

Why selecting features can help is visible directly from the fraction. Let \(R\) be the features useful for the patterns, \(N\) the features outside their vocabulary, \(T\) the features of a pattern. Then:

\[
J(R\cup N,T)=\frac{|R\cap T|}{|R\cup T|+|N|},
\qquad J(R,T)=\frac{|R\cap T|}{|R\cup T|}.
\]

Extraneous features increased the denominator without increasing the number of matches. Removing them lifts this penalty. This is the algebra of the code of E23. It does not prove that the order of all candidates becomes correct, and does not allow attributing the whole gain to the filtering: the A/B did not isolate this factor alone. [B05](BOOK-FORMULAS.md#b05).

### Applying a known scheme of order

E27 got **2/7 → 7/7** exact results of applying the scheme. The input already received the words, their POS and `SourcePattern`. Then the known scheme permuted the elements; one branch also removed a pronoun. For a pure permutation this is \(Y=P_\pi X\), for the whole implementation a conditional function \(Y=T_s(X)\). The benefit is that one known scheme can be applied to different words. Automatic recognition of the scheme and general translation were not checked by this experiment. [E27][e27-raw] · [B07](BOOK-FORMULAS.md#b07).

<a id="memory"></a>
## 7. What is already learned must be kept and must get into the answer

Here there are three especially illustrative cases.

**A new lesson must not overwrite old features.** In RETENTION-M1-01 a new paraphrase of the same route replaced the former features entirely. In the changed variant, for each input feature the maximum of the old and the new weight was kept:

\[
w_f^{new}=\max(w_f^{old},w_f^{lesson}).
\]

This is a formula of the experimental operation. Old features stop disappearing when a new vocabulary is added. On the panel the control acquired the new paraphrase, but lost the old one; the sum stayed 3/4. The change kept the old one and acquired the new one: **4/4**. The feature memory grew from 8 to 12. Contradicting corrections were not checked here: an unconditional maximum can retain outdated knowledge. [Primary report][retention].

**The content read must correspond to the chosen route.** In IDENTITY-M1-01 the system correctly chose LAB-A, then the common KNN search could fetch a more similar text of LAB-B. The change limited the last search to the chosen route:

\[
e^*=\arg\max_{e:\ route(e)=r}J(q,e).
\]

First the admissible set is determined, then the nearest element inside it is searched for. The trained memory was the same; the quality of the ready answer changed **2/3 → 3/3**. If the chosen route itself is wrong, such a filter will not correct it. [Primary report][identity].

**Writing and reading must denote a feature in the same way.** In KR01 the trainer saved `C#` as `csharp` and `.NET` as `dotnet`, while the reader only converted the query to lower case. Two entries identical in meaning turned out to be different strings. The same two replacements were added at reading: **2/4 → 4/4** right routes with a completely identical trained memory. [Primary report][kr01] · [Trainer][keyword-writer] · [Reader][keyword-reader].

The mathematical meaning of the last change: one normalization function \(n\) must give one key: \(n(\text{C\#})=n(\text{csharp})\). This is an operation on the features of the router, not a retraining of BPE.

In KH-EXT-01 an even earlier admission was corrected: four methods from four different files do not give a single fit consecutive pair. The former admission called a training that cleared the memory; the new one counted exactly the pairs and kept the memory with insufficient data. **4/4** former answers were kept instead of **0/4** after an empty update. This is retention of the state; the diversity of classes on this panel is not proven. [KHE][khe].

The link to the book is the necessity of a real path from the state to the result. If the answer in use \(f\) does not depend on the changed state \(\theta\), a change of \(\theta\) cannot change this answer through this path. The chain rule in Proposition 9.4 formalizes the dependence in a differentiable computation. In memory and routing the dependence is established by viewing the calling methods. [B09](BOOK-FORMULAS.md#b09).

<a id="transfer"></a>
## 8. How shared features can reduce the need for new lessons

For the neural part there is a separate mathematical link. In Theorem 9.5 the book derives the gradient of a linear output with softmax and cross-entropy:

\[
\nabla_W\ell_i=x_i^\top(p_i-t_i).
\]

\(x_i\) are the features of an example, \(p_i\) are the probabilities of the model, \(t_i\) is the right target. The correction joins **which features there were** and **what the error is**.

Now let us make our own short derivation. Fix the features and the bias, change only \(W\) by one ordinary SGD step. For another example \(j\) we get:

\[
\boxed{\Delta z_j=-\eta\langle x_j,x_i\rangle(p_i-t_i)}.
\]

Here \(z_j\) are the scores before softmax, \(\eta\) is the step size, and the dot product measures the common part of the features. If both examples require one class and the product is positive, a correction on the first raises the score of this class for the second as well. If there are no common directions, such a transfer through the output matrix is absent. If the features are similar but the right answers differ, a conflict arises. [Derivation with conditions](BOOK-FORMULAS.md#b03).

Exactly here the possibility to teach a general way of solving, rather than each phrase separately, is visible. **This is not a formula of a full AdamW/LoRA/DPO step and not a proof of a given reduction of the number of lessons.** For memory the analogous reuse happens through neighbours and composition, not through this gradient.

In E48 a real early effect of pre-training of a small network is preserved. After 56 new predicates the cold start gave about **14%**, the pre-trained one **34%**. By the end both versions arrived at **30.36%**. Therefore the final `passed=false` does not cancel the early benefit. But the warm variant additionally learned on 600 former predicates: a saving of new data does not equal a saving of the whole work. This is the network `Embedding → Linear → ReLU → Linear`, not a Transformer or LoRA. In its old backward there is a separate reservation about the order of updating the matrices, analysed in the source; the implementation should not be transferred as a model of correct SGD. [E48 raw][e48-raw] · [Reconciliation of the source][e48-study].

<a id="optimizer"></a>
## 9. LoRA and AdamW: keep not only the weights, but also the way to continue training

### What LoRA does in the viewed implementation

Instead of changing the large base matrix \(W_0\) a compact correction is used:

\[
\Delta W=\frac{\alpha}{r}BA,
\qquad Y=XW_0^\top+\frac{\alpha}{r}XA^\top B^\top.
\]

This is a notation of `LoraLinear.Forward` with dropout switched off and without the written-out bias of the base Linear. During training the code applies dropout to the input of the adapter branch. The size of the intermediate space equals \(r\); approximately \(r(d_{in}+d_{out})\) coefficients are stored. In RP01 q/v adapters are permitted: q influences the comparison of positions, v the content carried by them. [LoRA code][lora-code].

The book shows a low-rank structure of individual linear gradients, but Remark 9.24 directly limits the conclusion: this is not a theorem about the effectiveness of LoRA. A sum of many different simple corrections can have a high rank. [B08](BOOK-FORMULAS.md#b08).

A frozen output layer also does not mean a stop of all training. For a linear output \(\partial L/\partial h=g_zW_{out}^\top\), where \(g_z\) is the gradient of the loss with respect to the output scores. Theorem 9.5 gives \(g_z=p-t\) for cross-entropy; for DPO the contribution of both sides of the pair and an outer factor are added. The output coefficients can stay the same, while the error is still passed to the changeable inner layers. In the current RP01 the saved results show a change of the permitted adapters. However, a useful free generation on its small panels did not appear from this. [Analysis of the Student path][student].

### The positive experiment MC01

Here **the restoration of the optimizer between two lessons** was changed, keeping the weights of the model identical before the next lesson. In A the AdamW history was reset. In B the accumulated moments and the step number were carried over.

AdamW stores the mean gradient \(m\), the mean square of the gradient \(v\) and the step number \(t\):

\[
m_t=\beta_1m_{t-1}+(1-\beta_1)g_t,\quad
v_t=\beta_2v_{t-1}+(1-\beta_2)g_t^2,
\qquad \Delta w=-\eta\frac{\widehat m_t}{\sqrt{\widehat v_t}+\varepsilon}.
\]

The hats denote the correction for the start of accumulation. This is a formula from the AdamW code; for this experiment weight decay equals zero. After a full reset, at the first step \(\widehat m=g\), \(\widehat v=g^2\), therefore:

\[
\Delta w=-\eta\frac{g}{|g|+\varepsilon}.
\]

If \(|g|\) is substantially greater than \(\varepsilon\), even a small residual gradient gives a step close in absolute value to \(\eta\). The saved history changes the next step. **Identical weights with a different optimizer state do not mean an identical continuation of training.** [AdamW code][adam-code].

In MC01 after the reset the NLL error of both already learned rows almost doubled; the carry-over kept the former level. NLL here is a penalty for an insufficient probability of the right row; less is better. The margin (the advantage of the right answer over the alternative) for one task changed **+0.02023 → −0.04153** with the reset and **+0.02023 → +0.02803** with the carry-over. L2, the overall size of the change of the adapters, is **0.22997 against 0.01792**. This is a useful retention of a probabilistic skill. The experiment changed \(m,v,t\) together, therefore the whole effect must not be attributed to the second moment alone. The free answers did not become understandable. [MC01: protocol, raw and results][mc01].

### Where DPO is here

DPO changes the preference between the chosen and the rejected answer relative to a fixed comparison model. In the exact-pair mode of the viewed `DpoTrainer` the log-probability is summed over the positions of the answer mask. The mathematical form of the loss of one pair, without the outer weight of the pair:

\[
m=\beta\left[\log\frac{\pi_\theta(y_+\mid x)}{\pi_{ref}(y_+\mid x)}-
\log\frac{\pi_\theta(y_-\mid x)}{\pi_{ref}(y_-\mid x)}\right],
\qquad L=\log(1+e^{-m}).
\]

This is a formula of the exact-pair implementation of DPO, not Theorem 9.5 of the book. The legacy path uses an averaged log-probability and the numerical notation \(-\log(\sigma(m)+10^{-8})\); these paths should not be mixed. The full DPO gradient includes both sides of the pair and the derivative of the outer function. A positive preference does not yet guarantee a good answer in sequential free generation. [DpoTrainer][dpo-code].

In the current `VectorSignal` 60 coordinates are reduced to a common factor by **the number of active coordinates**. Two vectors with a different meaning but the same number of active slots give the same factor. So here it must not be claimed that each semantic coordinate entered the embedding or the KNN distance on its own. [Analysis of the gradient chain][dpo-study].

The distribution of roles in the required project pipeline: an external open Chinese model creates DPO candidates; **the role of the human in the choice and the quality evaluation is performed by CODEX with Astra 6 ultracode**. This is the required contract of roles. The authorship of concrete historical launches is determined by their own protocols; the current analysis does not claim a call of this external model.

<a id="tokenization"></a>
## 10. BPE: less repeated work and a different choice of what to merge

The book starts with the embedding operation \(E(v)=e_{\iota(v)}^\top W_E\): the number of a token selects a row of the table. Therefore a change of tokenization lies **before** the neural transformations; after a change of the vocabulary the correspondence of the numbers and the trained components must remain consistent. From this formula alone it does not follow that any new vocabulary will raise the quality. [B01](BOOK-FORMULAS.md#b01).

### BW01: count identical pieces through multiplicity

The ordinary BPE loop recounts the pairs in each repetition of one and the same piece. In BW01 one representative of a unique piece and the number of its repetitions were kept:

\[
\sum_{\text{all instances }s}n_s(a,b)
=\sum_{\text{unique }u}m(u)\,n_u(a,b).
\]

This is the same sum, only grouped. With the order of resolving ties and the merge operations preserved, the learned merges stay the same. In the published report: **80.5% fewer memory allocations** in both profiles with identical tokenizer states and outputs. The report and the edit were checked; the numerical `comparison.json` in the available GitHub response is represented by an LFS pointer, therefore a new reading of its raw is not claimed here. [BW01][bw01].

This is a saving in the cost of training the tokenizer. Grammar, KNN and neural quality were not improved by this comparison.

### BR01: take into account the number of non-overlapping replacements

In a series of identical tokens of length \(L\) there are \(L-1\) neighbouring pairs, but one merge pass will perform only \(\lfloor L/2\rfloor\) non-overlapping replacements. BR01 chose the pair taking the second number into account. With a small vocabulary budget this changed the chosen merge from `//` to `=>`.

On the lambda profile it came out **12 → 9 tokens**, but on the comments the advantage was lost; the whole exam panel gave **21 tokens against 20 for the control**. This is a good choice for one profile with a price on another. Ordinary BPE does not become "mathematically wrong": the criterion of distributing a limited merge budget changes. [BR01][br01].

<a id="internals"></a>
## 11. Internal matrices, attention, normalization and the backward pass

In many new experiments the mathematical function was kept and the cost of its execution was changed. This is a separate practical benefit: the same training transition can be performed with fewer memory allocations or less time of a concrete section.

| Where | What was changed | What is recorded in the saved experiment | Why the computation is preserved |
|---|---|---|---|
| Backward matrix multiplication, GRADB | Traversal of the elements in an order more convenient for memory | The section is faster by about 61–63%; the final weights are bitwise the same | The gradient is still \(dW=X^\top G\), the same products are summed |
| Permutation of the attention heads, AT01 | The address is computed by arithmetic instead of an array of coordinates per element | Allocations −8.67%; training matched bitwise | \(A\) and the values do not change, the address computations change |
| Summation in the normalization, RD01 | The last axis is read in a row | Allocations −4.8%; gradients, weights and answers are the same | The summands and their order are preserved |
| Backward averaging, MB01 | The needed row is obtained by dividing the index | Over four steps −860 160 bytes; training the same bits | The derivative of the mean and the factor do not change |
| Softmax in SFT, SEXP01 | \(e^{z_j-\max z}\) are kept for reuse | 35 840 repeated exponentials removed; training matched bitwise | The same number is used in the denominator and in the gradient |
| Gradient accumulation, AGC1 | An extra copy is removed, the mandatory protective copy is kept | Allocations −4.65%; weights and metrics are the same | The sum of the gradient contributions does not change |
| Reference in DPO, LC-REF-CACHE | The evaluation of an unchanged reference is reused for exactly the same material | Allocations −18.013%; the saved endpoints matched | A fixed function on the same inputs gives the same result |
| Length of a side of a DPO pair, PD01 | The empty right PAD tail is not executed | 60 of 616 positions removed; allocations −7.75% | With causal attention a future PAD does not influence earlier positions, and the excluded targets do not enter the loss |

Sources: [GRADB][kgb], [AT01][at01], [RD01][rd01], [MB01][mb01], [SEXP01][sexp], [AGC1][agc], [reference cache][refcache], [PD01][pd01]. The other local optimizations are present in the search cards and in [the register of candidates][required].

The limits here are different. In PD01 the weights match within a tolerance, not bitwise. In part of the experiments a smaller number of allocated bytes was accompanied by a larger memory peak or time. One time measurement does not establish a stable speed-up, and a speed-up of one section by 62% does not mean a speed-up of the whole training by 62%. The equality of the saved weights is given from the protocols; the binary weights of all these experiments were not loaded and compared anew.

The mathematical supports of the book are multiplication and weighting in attention, linear gradients and the softmax Jacobian. For softmax the correct formula \(J=\operatorname{diag}(p)-pp^\top\) is in §9.8.1, PDF323. In Figure 9.2 there is an error of coefficients marked in the library; it is not carried over into this explanation. [B02, B03 and B10](BOOK-FORMULAS.md#b10).

<a id="evidence"></a>
## 12. How to keep the meaning of the results in the next passes

A positive result must be kept exactly at the measured scale. The early effect of E48 remains useful with an equal final. The correction of memory reading remains useful even if the weights did not change. The reduction of memory allocations remains useful without a growth of accuracy. At the same time the value `passed=true`, the number of changed tensors or a high preference do not by themselves mean a good free generation.

Therefore four links are pinned in the RAG: **a concrete launch → the changed stage → the observed result → the applicable mathematical support**. Each result has limits: the composition of the panel, the compared variants, repeated inputs, negative cases and the availability of the primary files.

A short E number is not a unique address. For example, E06 in `34.Experiments` and E06 in `35.ExperimentsV2` are different algorithms. In the first, the field `accuracy` was computed from compressibility \(100(1-\mathrm{bpc}/7)\); the number 93.50% must not be turned into an accuracy of code prediction. The search key includes the repository, the path, the implementation and the concrete run. [Historical reconciliation][history] · [Definition of the metric in E06][e06-code].

Related sections for continuation: [formulas with conditions](BOOK-FORMULAS.md), [search cards and routes](RETRIEVAL.md), [map of the source documents](SOURCE-INDEX.md), [passport of the check](REVIEW.md).

[ttrain]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/T-TRAIN-CONTEXT-01/results/report.md
[context-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/Rp01Micro/TTrainContext/ContextualDictionary.cs#L67-L112
[e25-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E25-PATTERN-CLASSIFIER/results/run-2026-05-01-001.json
[pattern-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/12.SemanticCompiler/Translation/PatternClassifier.cs#L22-L113
[pq01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/PQ01/results/attempt-0001/report.md
[p125]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P125-enru-memory-01/report.md
[ingress]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/translation-memory-ingress-01/report.md
[p25]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-18/P25-enru-cold-01/report.md
[translation-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/27.TranslationDomain/TranslationTrainedUnits.cs#L254-L330
[e09-study]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/38-e09-transfer-labels-and-opt-in-consumer.md
[mksc]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/report.md
[mksc-a]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/A/arm.json
[mksc-b]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MKSC01/results/attempt-0001/B/arm.json
[ng01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/NG01/r/attempt-0001/report.md
[required]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/required-changes.md
[e18-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E18-DOMAIN-CLASSIFIER/results/run-2026-05-01-002.json
[e18-study]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/20-domain-routing-positive-mechanism.md
[e22-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E22-DATASET-ROUTER/results/run-2026-05-07-002.json
[e40-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E40V2-TRUST-SCORER/results/run-2026-05-01-002.json
[e40-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E40TrustScorerV2.cs#L22-L140
[e24-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/e01-e53-tier4-20260507-190227/E24-ATTRIBUTED-ROUTER/results/run-2026-05-07-001.json
[e24-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E24AttributedRouter.cs
[e06-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/34.Experiments/Experiments/E06AstRoslyn.cs#L45-L112
[e23-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E23-BEAUTIFIER/results/run-2026-05-01-002.json
[e23-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E23Beautifier.cs#L88-L155
[e27-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E27-PATTERN-REORDERER/results/run-2026-05-01-001.json
[retention]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-MODE1/results/RETENTION-M1-01/report.md
[identity]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/experimets/results/2026-10-20/IDENTITY-M1-01/report.md
[kr01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/KR01/results/report.md
[keyword-writer]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/26.TrainableRouter/Training/RoutingProfileTrainer.cs#L93-L108
[keyword-reader]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/26.TrainableRouter/Training/BaselineKeywordCandidateGenerator.cs#L36-L63
[khe]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/KHE/results/report.md
[e48-raw]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/results/E48-DOMAIN-BOOTSTRAPPER/results/run-2026-05-01-001.json
[e48-study]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/54-e48-early-learning-and-probe-gradient-boundary.md
[lora-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/10.LoRA/LoraLinear.cs#L112-L125
[student]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/12-student-update-to-generation-path.md
[adam-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/04.TrainingLoop/Optimizers/AdamW.cs#L72-L106
[mc01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MC01/results/attempt-0001/report.md
[dpo-code]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/11.DPO/DpoTrainer.cs#L1002-L1141
[dpo-study]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/41-current-dpo-gradient-chain-source-review.md
[bw01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/BW01/results/attempt-0001/report.md
[br01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/BR01/r/0001/report.md
[kgb]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/KGB/results/report.md
[at01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/AT01/a001/results/report.md
[rd01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/RD01/a001/results/report.md
[mb01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/MB01/a001/results/report.md
[sexp]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/SEXP01/results/attempt-0001/report.md
[agc]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/AGC1/results/report.md
[refcache]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/N61-REF-CACHE/results/report.md
[pd01]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/experiments-v2/RP01-MICRO/PD01/results/attempt-0001/report.md
[history]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/docs/plans/replanning-possible-diffs/01-historical-experiments-and-comparability.md
