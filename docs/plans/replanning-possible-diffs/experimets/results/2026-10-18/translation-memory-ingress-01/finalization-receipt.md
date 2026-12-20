# The writing of the report

After the two measuring processes there were no new launches of training, inference, tests and builds. The writing of the documents did not change the frozen inputs, materialized batches, raw outputs, scores or the stored states.

The first attempt `node finalize-evidence.cjs` ended with exit 1 before the execution of the script: `SyntaxError: missing ) after argument list`, line 59, because of Markdown backticks inside a JavaScript template literal. The escaping is corrected only in the auxiliary writer of the report. The repeated writing ended with exit 0; the result is in `finalization.log`. This is an error of the preparation of the document, not a launch/repetition of the experiment.

For the publication only the text source, the documentation, the harness and the receipts are listed in `commit-files.txt`. DLL/PDB, gzip, build output, intermediate files and checkpoint states are not included. The old `source-before/Program.cs` also remains locally; its canonical source is `51c853cfa6a7a4ff8621fb4264519cc71dccb38d:27.TranslationDomain.Tools/Program.cs`, SHA256 `13a66aa2ac20f4ba95eb5a119228c271b44f513b1f0a67016164af365cba6522`.
