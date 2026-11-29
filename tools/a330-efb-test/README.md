# a330-efb-test

Offline tests for the iniBuilds A330 EFB reader (`MSFSBlindAssist/Resources/coherent-a330-efb-agent.js`).
Each fixture is the tablet's `#iniEFB` element captured from the live sim; `harness.js` loads one into
jsdom with the real agent and replays its sim variables, and `listing()` returns what the agent lists.

Run: `npm ci`, then `npm test`.

Capture a page (close MSFSBA first: one inspector connection a view):

    tools/coherent-eval.ps1 -Title iniEfbA330 -PreFile MSFSBlindAssist/Resources/coherent-a330-efb-agent.js -ExprFile tools/a330-efb-test/capture.js

`capture.js` redacts the third-party fields (its `REDACT_IDS` and `REDACT_SECTIONS` lists, the only copy),
and `secrets.test.js` fails on any fixture holding a credential, a key-like run or an e-mail address.
