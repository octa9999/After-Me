# HeyClicky 1.1.3 recovery baseline

This folder preserves the reconstructed source checkpoint used before the Open Clicky and After Me changes. It was recovered from the Windows application using REA and managed decompilation. The baseline is reconstructed C#, not the original developer repository. Some decompiler output needs compatibility repairs. The current implementation lives in the root managed directory.

- managed contains the original recovered managed projects and reconstructed browser host.
- resources/ClickyBrowserExtension and browser-extension retain the recovered extension source.
- native-pseudocode contains Ghidra output and function inventories for the native browser host. This is analysis material and cannot be compiled as the original program.
- SOURCE_RECOVERY.json records artifact hashes and provenance. RECOVERY_PARITY.md records the evidence and limitations. LICENSE applies to the recovered first-party code only.

Compare the baseline with the root implementation to understand changes. Start with ../../AGENTS.md and ../../PORTING_GUIDE.md. Third-party runtimes, reference assemblies, original executables and media remain local and are not included. Obtain licensed dependencies independently.