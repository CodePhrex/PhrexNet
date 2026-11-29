# Sprint 09 Windows UI acceptance

Status: pending execution; CI success does not establish manual acceptance.

Use the Windows x64 artifact for the exact PR head. No live network traffic is required. Open Network Discovery and use documentation-range CIDR `192.0.2.0/24`.

| Case | Action | Expected |
|---|---|---|
| 1 | Read fixtures without confirming | Rejected; no evidence rows |
| 2 | Confirm and read fixtures | Two synthetic rows: 192.0.2.2 443/tcp and 192.0.2.3 53/udp; confirmation resets |
| 3 | Exclude 192.0.2.2, confirm and read | Only 192.0.2.3 53/udp |
| 4 | Confirm, then edit CIDR or exclusions | Confirmation and both result fields clear |
| 5 | Confirm, then navigate away and back | Confirmation and both result fields clear |
| 6 | Read fixtures again without confirming | Rejected |
| 7 | Use malformed CIDR and confirm | Rejected; confirmation resets |

Record artifact ID, commit SHA, Windows version, case outcomes and any defects. Do not mark acceptance complete until executed. Do not use customer data or live scans.
