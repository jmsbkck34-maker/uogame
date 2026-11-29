# Shard rules (read first)

These come before everything else in this repository.

## Never edit the client patch by hand

- **Do not edit `client-package/classicuo-patches/classicuo-shard.patch`** (or any other `.patch` file). It is generated from the ClassicUO source with `git diff`; hand-written hunks break it.
- To change the client, write what you want in a new file `client-package/classicuo-patches/requests/<short-name>.md`: which ClassicUO source file, what to change and why (code snippets welcome). Claude applies it to the source, rebuilds the client and regenerates the patch.
- The same goes for server code (`Projects/`): describe it in `client-package/classicuo-patches/requests/` or in your hand-off message instead of committing C# changes, unless you were asked to.

## Art work

- Start at `tools/HELPER-START-HERE.md`. Push art to `shard/custom-features` (`git pull` first). Run the checkers (`animforge.py check`, `worldart.py check`) before pushing.
- Original art only; never commit files exported from the official UO client.

---

Read and follow all instructions in CLAUDE.md in this repository's root.
