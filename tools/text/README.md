# Game text in our own words

The game's text (item names, messages, window and menu text) comes from numbered lines ("clilocs"). Our wording
goes in **`Clilocs.txt`**: one line each, the number, a tab, the text. The client reads it after the official text
file, so our line wins; anything not rewritten yet still shows the official wording. `shardpack.py build` copies
it into the pack, and the launcher points the client at it.

1. **Make the local reference** (once, and after a client update): EA's wording, on this computer only.
   ```
   dotnet run -c Release --project tools/text/clilocdump -- "<UO folder>/Cliloc.enu" tools/text/local/ea-cliloc.tsv
   python tools/text/textlist.py
   ```
   `local/` is git-ignored: **never commit EA's text**. (`clilocdump/BwtDecompress.cs` is from ClassicUO, BSD-2.)
2. **Pick lines** from `TEXT-LIST.md` (round A first: what players see most), read what each says in
   `local/TEXT-LIST-reference.md`, and write our own wording into `Clilocs.txt`.
3. **Keep** every `~1_NAME~` placeholder and `<tag>` from the original: the game fills them in.
4. **Check**: `python tools/text/checktext.py` (placeholders, tags, duplicates), then `python textlist.py` to
   update the counts.

Voice: plain and clear first, a little warmth; "you", not "thou" (except where a character speaks old-style on
purpose). Short lines stay short.
