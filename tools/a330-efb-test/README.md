# a330-efb-test

Offline tests for the iniBuilds A330 EFB reader (`MSFSBlindAssist/Resources/coherent-a330-efb-agent.js`).
Each fixture is the tablet's `#iniEFB` element captured from the live sim; `harness.js` loads one into
jsdom with the real agent and replays its sim variables, and `listing()` returns what the agent lists.

Run: `npm ci`, then `npm test`.

Capture a page (close MSFSBA first: one inspector connection a view):

    tools/coherent-eval.ps1 -Title iniEfbA330 -PreFile MSFSBlindAssist/Resources/coherent-a330-efb-agent.js -ExprFile tools/a330-efb-test/capture.js

After a SimBrief download: a capture of any page then carries the plan in the OFP page's `pre`. The
capture keeps only the plan's first 53 lines (header, weights, fuel; the route comes after). Before
committing, replace the flight number (XXX0000, and the ATC callsign form XXX000), the departure and
arrival ICAO and IATA codes (DDDD/DDD, AAAA/AAA), the airport names (DEPARTURE AIRPORT-ARRIVAL AIRPORT)
and the registration (REG), and drop the dispatcher line and everything after it. `secrets.test.js`
checks the length and that the flight line starts with XXX0000, nothing else. The 53-line cut assumes
SimBrief's default OFP layout: check by hand that no route line is left.

Once the FMS is programmed, the Dashboard's Flight Details show the departure, arrival, alternate and
flight number in every capture: replace those by hand too before committing it.

`capture.js` redacts the third-party fields (its `REDACT_IDS` and `REDACT_SECTIONS` lists, the only copy),
and `secrets.test.js` fails on any fixture holding a credential, a key-like run or an e-mail address.
