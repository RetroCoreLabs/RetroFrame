# Known problems

## B1 - The fix for a double theme refresh is not checked by any test

`ThemeManager.Initialize` can be called twice: once with no saved choice while a missing home folder is settled,
then with the real one. Each call used to add another handler for Windows switching between light and dark, so the
theme refreshed once per call. Commit 058cfa4 removes the first handler before adding the second.

No test proves it: the headless test runner cannot switch Windows between light and dark, and RetroCommander's tests
cannot either. It stays open until a test can raise that switch (for example a test platform whose colour settings
can be changed) and count the refreshes.
