# Formulas: what exactly the book explains

[Explanation of the experiments in plain language](SIMPLE-EXPLANATION.ru.md) · [Navigation through the RAG](README.md)

Here are collected the formulas that help to understand the verified mechanisms. Each card states **at which stage the change happens**, what the book says and what conclusion we draw ourselves. The formulas of the Jaccard and permutation algorithms are taken from the code of the experiments; they are not attributed to the author of the book.

The links are pinned to snapshots of 23 October 2026: the book: `d80d25515ba7e475a1cd9111d3f012e9b3805bee`, the code: `916c93cc96a674fd65d82b382c5277532fc5b717`. The scope of this bundle is the fragments of the original named below and their check notes. The numbers of the results of the experiments and the limitations of the comparisons are given in [the main explanation](SIMPLE-EXPLANATION.ru.md).

## Quick choice

| Question | Card | Stage |
|---|---|---|
| Was the splitting of the text or its features changed? | [B01](#b01) | Tokenization, embedding |
| What does "a matrix of probabilities" mean? | [B02](#b02) | Attention and the output head |
| Why can a lesson help on another example? | [B03](#b03) | Shared features and the gradient |
| How is the nearest example chosen? | [B04](#b04) | kNN and memory |
| What does the feature filter of E23 do? | [B05](#b05) | Preparing features before kNN |
| What do the POS bigrams of E25 preserve? | [B06](#b06) | Representation of order and classification |
| What does the permutation of E27 change? | [B07](#b07) | Applying a known rule |
| Why can LoRA be compact? | [B08](#b08) | Parametrization of the correction |
| Why may training not affect the answer? | [B09](#b09) | The backward pass and the consumer of the state |
| How to pass the error correctly through softmax? | [B10](#b10) | Softmax backward |

<a id="b01"></a>
## B01. Tokenization and embedding: a symbol and the address of its vector

**Stage:** first the text is split into tokens, then each token is assigned a vector.

**The book: Definition 1.2, printed p. 3 / PDF 39:**

$$
E(v)=e_{\iota(v)}^\top W_E.
$$

[Definition and explanation][b1].

$v$ is a token, $\iota(v)$ is its index, $W_E$ is the table of vectors. The expression on the right simply selects from the table the row with the needed number.

Tokenization is responsible for **which units came out of the text**. Embedding is responsible for **by which numbers each unit is represented**. POS tags, word roles, AST features and domain predicates can be added at other stages. Their appearance does not yet mean that the BPE tokenizer was changed.

**Our consequence.** If the index of a token changed, while the linked tables and the memory kept the former correspondence, the same number will mean something else. Therefore retraining the tokenizer requires consistency with those components that use its indices.

This is a condition of consistency, not a ban on changing the tokenizer. This formula also does not prove that a new BPE vocabulary improves the quality of a concrete experiment.

<a id="b02"></a>
## B02. The attention matrix and the probabilities of the output words

**Stage:** the internal mixing of information in the Transformer. This differs from the choice of the final word.

**The book: Definition 2.1, Eq. 2.3–2.4; printed pp. 30–31, 33, 38 / PDF 66–67, 69, 74:**

$$
Q=XW_Q,\qquad K=XW_K,\qquad V=XW_V,
$$

$$
L=\frac{QK^\top}{\sqrt{d_k}},\qquad
A_{ij}=\frac{\exp L_{ij}}{\sum_r\exp L_{ir}},\qquad
Y=AV.
$$

[Q/K/V][b2q] · [Attention scores][b2s] · [Weights and the output of a head][b2v].

$X$ are the current representations of the positions. From them the queries $Q$, the keys $K$ and the passed data $V$ are obtained. A query is compared with the keys. Softmax turns the results of the comparison into weights by which the data are mixed.

Here it is important to distinguish:

| Object | Its meaning |
|---|---|
| $W_Q,W_K,W_V$ | Parameters of the transformation, which can be trained |
| $L$ | Scores of the link between positions for the current input |
| $A$ | Attention weights: what share of information is taken from each position |
| $p=\operatorname{softmax}(xW_D+b_D)$ | Probabilities of the output words or classes |

$A$ is computed anew for the input. It is not a constant table "which word after which". $Y=AV$ is the output of one head before the common output projection $W_O$.

**Our consequence.** The scores can be written as $L=XMX^\top/\sqrt{d_k}$, where $M=W_QW_K^\top$. Therefore both the parameters and the representation $X$ influence the comparison. But if an experiment uses Jaccard and kNN, its actual work must be explained by these operations, not declared a change of attention.

<a id="b03"></a>
## B03. Shared features: how a correction can transfer to another example

**Stage:** training a linear output head on numerical features.

**The book: §9.3 and Theorem 9.5, printed pp. 281–282 / PDF 317–318:**

$$
\nu_m=A_mW_D+b_D,\qquad
z_m=\operatorname{softmax}(\nu_m),
$$

$$
\delta_m=z_m-t_m,\qquad
\frac{\partial L_m}{\partial W_D}=A_m^\top\delta_m.
$$

[The output head and loss][b3h] · [Theorem 9.5][b3g].

$A_m$ are the features of an example, $z_m$ are the predicted probabilities, $t_m$ is the right target. The correction depends at the same time on **what was at the input** and on **in what the output was wrong**.

### Our consequence under explicitly set conditions

For clarity, denote the features by $x_i$, the probabilities by $p_i$, the output matrix by $W$. Fix the features and the bias and update **only $W$** by one ordinary SGD step:

$$
W^+=W-\eta x_i^\top(p_i-t_i).
$$

Then on another example $j$:

$$
\boxed{\nu_j^+-\nu_j
=-\eta\langle x_j,x_i\rangle(p_i-t_i)}.
$$

This formula is obtained by substituting $W^+$ into $\nu_j=x_jW+b$. It is not printed in the book as a separate theorem.

**Simple meaning:** a shared feature links examples. A correction on one of them can affect the other, because both use one and the same matrix and overlapping features.

If the dot product is positive and both examples require one class $c$, then its score on the second example changes by

$$
\Delta\nu_{j,c}
=\eta\langle x_j,x_i\rangle(1-p_{i,c})\ge0.
$$

Other classes with this one-hot target do not get a positive correction. This shows the useful direction of transfer **in this limited case**.

**Boundary:** similar features with different right answers can interfere with each other. The formula does not say by how much the training will be shortened. It also does not describe a full Transformer, AdamW, LoRA or DPO. In kNN without an update of such a matrix the transfer happens differently: through the use of a saved similar example, as in [B04](#b04).

<a id="b04"></a>
## B04. kNN: the meaning of similarity is set by the features and the comparison formula

**Stage:** the representation of an object, the search for neighbours and the choice of an answer from memory.

**The code of the experiment: Jaccard:**

$$
J(F_1,F_2)=
\frac{|F_1\cap F_2|}{|F_1\cup F_2|},
\qquad d_J=1-J.
$$

[POS bigrams and voting in PatternClassifier][e25] · [Comparison of patterns E23][e23].

$F_1,F_2$ are sets of features. The numerator counts the shared features, the denominator all different features of the two objects. In these implementations the distance for two empty sets is separately set equal to zero.

kNN finds the nearest saved representations. Then the concrete algorithm either takes the answer of the neighbour or votes over several labels. In E25 the three nearest examples and the majority of their labels are used.

**Why this can help:** different words and phrases can have a similar structure. Then one example becomes a useful neighbour for another. It is not required to store a separate answer for each surface wording.

**Why this may not help:** if the features erased an important difference, a wrong answer can also look nearest. Reliability depends on whether the role, the negation, the language and other features essential for the task are preserved.

**Link to the book.** [Definition 1.2][b1] explains the transition from symbols to a numerical representation. In §2.1.3, printed p. 36 / PDF72, a [cosine score][b4c] is given separately:

$$
s(q,k)=\frac{qk^\top}{\|q\|\|k\|}.
$$

For non-zero vectors cosine compares directions, ignoring a common positive scale. Jaccard compares sets. These formulas must not be substituted for each other when explaining concrete code. The book does not prove a positive result of the Jaccard experiments of Xiigen.

<a id="b05"></a>
## B05. E23: a feature filter before choosing a pattern

**Stage:** preparing the query before the kNN comparison. The attention formula and LoRA do not change here.

**The code of the experiment.** E23 builds `TemplateVocab` from the features of all patterns and leaves in the input only the features of this vocabulary. Then it compares the result with the patterns by Jaccard distance. [The code of the projection and the distance][e23].

### Our algebraic explanation of the code

Let $P$ be the original features, $V$ the vocabulary of the patterns:

$$
R=P\cap V,\qquad N=P\setminus V,\qquad P=R\cup N.
$$

For a pattern $T\subseteq V$:

$$
J(P,T)=\frac{|R\cap T|}{|R\cup T|+|N|},
\qquad
J(R,T)=\frac{|R\cap T|}{|R\cup T|}.
$$

With non-empty denominators the second score is not less than the first. The features $N$ did not match any element of the pattern, but increased the denominator. The filter removes this penalty.

**Simple meaning:** verbosity and additional details of a file stop reducing the similarity merely because these details do not exist at all in the language of the patterns.

**The limit of the result.** Raising individual scores does not guarantee the right choice between candidates. If the vocabulary of patterns threw out essential information, the result can get worse. The baseline of E23 is not the same kNN without projection: the experiment does not isolate a separate effect of this filter alone. Besides, the expected description in the runner is built from the same predicates; this is not an independent check of the whole semantics of the program.

The link to [B01](#b01) is the choice of representation; the formula of this section itself is derived **from the code**, not from a theorem of the book.

<a id="b06"></a>
## B06. E25: neighbouring POS pairs preserve part of the order

**Stage:** the representation of a sequence and the classifier of its scheme.

**The code of the experiment:**

$$
\phi(s)=
\{(\mathrm{POS}_i,\mathrm{POS}_{i+1}):1\le i<n\}.
$$

This is a notation of building the set of neighbouring POS pairs. The code compares such sets by Jaccard and chooses the majority among the three nearest saved sequences. [Train, Predict and distance][e25].

**Simple meaning:** individual tags say which parts of speech are present. Neighbouring pairs additionally say which of them go next to each other and in which direction. Therefore the comparison uses more information about the form of the phrase.

### The book: why a loss of order creates a limitation

Proposition 5.15, printed pp. 138–139 / PDF174–175:

$$
T(\Pi X)=\Pi T(X).
$$

[Conditions and proof][b6].

In the absence of positional encoding and a causal mask and with weights shared across positions, a permutation of the input rows only permutes the output rows. If the result is then read in a way that does not depend on order, such permutations are indistinguishable. For this situation the book derives a lower bound of the cross-entropy through the remaining uncertainty of the label:

$$
\mathbb E[\mathcal L_{\mathrm{task}}]
\ge H(Y\mid\operatorname{Sym}(X)).
$$

**The link to E25, our explanation:** the information that must be distinguished must be preserved in the representation. Bigrams preserve part of the local order, which a set of single tags loses.

**Boundary:** E25 already receives POS; [the data are generated from fixed synthetic patterns][e25gen]. Sets of bigrams lose multiplicity and in the general case do not encode the whole order, gender and semantic roles. The theorem of the book is not a theorem of the quality of E25. It also does not claim that ordinary Transformers do not take order into account: positional signals and the causal mask change its conditions.

<a id="b07"></a>
## B07. E27: applying a known rule of order

**Stage:** a permutation or selection of already provided words by a known scheme.

**The code of the experiment.** The runner passes `TaggedWord`, POS and `SourcePattern`. For example, one of the real cases sets `I check add` with the scheme SOV and expects `I add check`. [The inputs and the evaluation of E27][e27runner].

For the case of a pure permutation it is convenient to write:

$$
Y=P_\pi X.
$$

$P_\pi$ means "pick the elements of the list in the given order". This is a mathematical notation of the action; the implementation uses operations with lists.

The full algorithm is better written like this:

$$
Y=T_s(X),
$$

where $s$ is the known scheme. The reason: the branch `IMPERATIVE_VS` removes pronouns with `PosTag3`, therefore not all of the logic is a permutation. [The table of transformations][e27].

**Simple meaning:** one rule defines the work with the position and the type of a word, not with a single memorized phrase. It can be applied again when a new row corresponds to the same scheme.

**Boundary:** in the experiment the scheme and the tags are already given. Their automatic recognition, the training of a vocabulary or general translation are not proven here. The result of applying a table of rules is not a result of LoRA training. The book in [B06](#b06) explains the importance of order, but the correctness of each concrete permutation is set and checked by the algorithm itself.

<a id="b08"></a>
## B08. LoRA: a compact correction and the limit of the rank argument

**Stage:** changing the parameters of the model through a separate compact addition.

**The code of the implementation:**

$$
Y=\operatorname{base}(X)
+s\,\operatorname{Dropout}(X)A^\top B^\top.
$$

[LoraLinear.Forward][lora].

In this implementation $A$ has the size $r\times d_{\mathrm{in}}$, and $B$ has $d_{\mathrm{out}}\times r$. With dropout switched off, the correction to the operator for row vectors equals:

$$
\Delta W_{\mathrm{row}}=sA^\top B^\top,\qquad
\operatorname{rank}\Delta W_{\mathrm{row}}\le r.
$$

Storing it needs $r(d_{\mathrm{in}}+d_{\mathrm{out}})$ coefficients. This is less than $d_{\mathrm{in}}d_{\mathrm{out}}$ when a sufficiently small $r$ is chosen.

**Simple meaning:** instead of an independent change of all coefficients of the full matrix, the model learns a correction built from a limited number of shared directions. The parameters permitted for training and the freezing of the base are set by the owner of the training; one adapter class does not define the whole training contract.

### The book: why such an idea is mathematically natural

Proposition 9.22 and Theorem 9.23, printed pp. 298–299 / PDF334–335:

$$
G_{\mathrm{one\ example}}=x^\top\delta,\qquad
G_{\mathrm{batch}}=A_{\mathrm{act}}^\top\Delta,
$$

$$
\operatorname{rank}G_{\mathrm{batch}}
\le\min\bigl(\operatorname{rank}A_{\mathrm{act}},
\operatorname{rank}\Delta\bigr)
\le\min(B,d,D).
$$

[The local contribution][b8local] · [The batch gradient][b8batch].

$A_{\mathrm{act}}$ here is the matrix of activations of the batch, **not the LoRA parameter $A$**. In this bound $B$ is the number of counted elements of the batch, and $d,D$ are the dimensions of the hidden state and of the output. The correction consists of a combination of features and errors. When the contributions of many examples are similar, their compact representation can turn out to be useful.

**The author's boundary:** [Remark 9.24][b8limit] directly says that this is not a theorem about LoRA and not a proof of the effectiveness of a concrete fine-tuning. One contribution has a rank of not more than one, but the sum of different contributions can have a high rank. Therefore a small correction can be insufficient. A change of parameters by itself also does not prove an improvement of the answer.

<a id="b09"></a>
## B09. The chain rule: a change must reach the answer

**Stage:** backpropagation of the error and the use of the changed state in the answer.

**The book: Proposition 9.4, printed p. 278 / PDF314:**

$$
M_x=M_yJ_{y\leftarrow h}J_{h\leftarrow x}.
$$

[The composition formula][b9].

$M_y$ is the incoming error signal, and the $J$ describe how each intermediate step depends on the previous one. The backward signal passes along this chain to the inner part.

**Simple meaning:** it is not enough to compute the error at the output. It must be passed to where the parameters permitted for change are. Then the answer path in use must read exactly the changed state.

**Our consequence.** If a concrete output does not depend on the parameter $\theta$ at all, then

$$
\frac{\partial f}{\partial\theta}=0,
$$

a change of $\theta$ also does not affect this output through this path. This explains why training an unused classifier does not improve a route that bypasses it.

Here the condition is **the absence of dependence**, not an accidental zero gradient at one point. The place of the break itself is established by the code and the saved data. The chain rule does not allow guessing which component of the project is broken.

<a id="b10"></a>
## B10. Softmax backward: we use the formula of the main text

**Stage:** passing the error through the transformation of scores into probabilities.

**The book: §9.8.1, printed p. 287 / PDF323:**

$$
J_{\mathrm{softmax}}(s)
=\operatorname{diag}(a)-aa^\top,\qquad
a=\operatorname{softmax}(s),\qquad
J\mathbf1=0.
$$

[The Jacobian formula][b10].

If one and the same number is added to all scores, the probabilities do not change. The equality $J\mathbf1=0$ expresses this property for a small correction.

**Our component-wise notation of the same formula:**

$$
g_{s,j}
=a_j\left(g_{a,j}-\sum_k a_kg_{a,k}\right).
$$

From the backward signal of each position the common weighted level is subtracted; then the remainder is multiplied by its probability.

**A reservation about the original:** in Figure9.2 on PDF319 inconsistent scale factors are printed. In [check note 86][note86] and [note 88][note88] this is analysed separately. For already scaled logits there is no additional coefficient. If the derivative is taken with respect to the scores before the division by $\sqrt{d_k}$, one common factor $1/\sqrt{d_k}$ multiplies **the whole** Jacobian.

## How to use this map in the next pass

For each conclusion link three things: the concrete consumer and its change, the saved result on a definite task, the mathematical formula with its conditions. The formula explains the mechanism; the number of the improvement is taken from the experiment. If the code changes memory or features, the description must name exactly this stage.

For checking the results and the practical limitations go to [the main explanation](SIMPLE-EXPLANATION.ru.md), for searching documents to [the RAG index](README.md).

[b1]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0037-0043-ch01-embeddings-and-sinusoidal.md#definition-1-2
[b2q]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0064-0075-ch02-single-head-and-scores.md#definition-2-1
[b2s]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0064-0075-ch02-single-head-and-scores.md#equation-2-3
[b2v]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0064-0075-ch02-single-head-and-scores.md#equation-2-4
[b3h]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0312-0317-ch09-motor-taxonomy-and-related-work.md#section-9-3
[b3g]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0318-0324-ch09-mlm-graph-feedforward-and-softmax.md#theorem-9-5
[b4c]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0064-0075-ch02-single-head-and-scores.md#pdf-0072
[e23]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E23Beautifier.cs#L88-L155
[e25]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/12.SemanticCompiler/Translation/PatternClassifier.cs#L39-L86
[e25gen]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/12.SemanticCompiler/Translation/PatternClassifier.cs#L89-L113
[b6]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0172-0178-ch05-refinements-equivariance-and-stability.md#proposition-5-15
[e27]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Infrastructure/PatternReorderer.cs#L12-L75
[e27runner]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/35.ExperimentsV2/Experiments/E27PatternReorderer.cs#L24-L112
[b8local]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0330-0334-ch09-sa-maps-and-low-rank-motors.md#proposition-9-22
[b8batch]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0330-0334-ch09-sa-maps-and-low-rank-motors.md#theorem-9-23
[b8limit]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0335-0341-ch09-motor-rank-anisotropy-and-bounds.md#remark-9-24
[b9]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0312-0317-ch09-motor-taxonomy-and-related-work.md#proposition-9-4
[b10]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/source/0318-0324-ch09-mlm-graph-feedforward-and-softmax.md#display-9-softmax-jacobian
[lora]: https://github.com/lubochka/llm_mvp_core/blob/916c93cc96a674fd65d82b382c5277532fc5b717/10.LoRA/LoraLinear.cs#L114-L130
[note86]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/notes/86-mlm-primary-motor-and-computational-graph.md
[note88]: https://github.com/lubochka/xiigen-planning/blob/d80d25515ba7e475a1cd9111d3f012e9b3805bee/llm%20mvp/math-theory/giansalvo-transformer-vol1/notes/88-convex-values-and-softmax-tangent-motor.md

