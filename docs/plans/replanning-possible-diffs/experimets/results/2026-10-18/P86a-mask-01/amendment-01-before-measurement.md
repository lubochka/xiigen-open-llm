# A change of the available build before the measurement

The first build of the harness ended with exit 0. The first launch ended with exit 2 on the source checksum guard before the numerical measurements. The Debug DPO PDB contains the checksum D64035DD367CFBF204A6950331BA963B0B9B13BD1B6F15EC55A5B67112BABB2B; the current DpoTrainer.cs has CDBF7CABCB30AB1FE9262254B43CFB2210EDB7A68276A24D5181E00F5845F704. This is not a LF/CRLF difference. The raw files of the first attempt and its harness are kept in `attempt-01-stale-debug`.

In the Release PDB a byte scan found the current source checksum. This is only the choice of a candidate, not a proof of the origin. Before any measurements the new attempt must pass the same full metadata guard: the right document, the checksum, the PDB content ID, the DLL debug entry, the hash of the actually loaded DLL.

Only the paths of the existing reference DLLs are changed from Debug to Release. The inputs, the formula, the tolerances, the number of coordinates, the sweep and the expected edges are the former ones. The production project is not rebuilt. Neural updates=0.
