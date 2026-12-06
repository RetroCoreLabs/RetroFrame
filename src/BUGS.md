# Known problems

## B1. CopyOld sometimes cannot rename its finished copy (seen 2026-12-06)

`AppFolders.CopyOld` copies an old folder to `<name>.copying` and then renames it to `<name>`. On this
machine the rename failed in 2 of 5 full test runs with "Access to the path ...\discs.copying is
denied" (`AppFoldersTests.CopyOld_ChecksTheFreeSpace`, `AppFolders.cs` line 407, from `Directory.Move`).
The test passes on its own and in the other runs. Cause not proved: something on Windows holds the
just-written files open for a moment (a virus scanner or the search indexer are the usual ones), but
that has not been measured. For a user it means one old folder is left in its old place that run and
listed as not copied; nothing is lost. Open until the cause is measured and fixed. The test is not
changed or skipped.
