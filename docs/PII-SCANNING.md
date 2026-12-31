# PII scanning

`tools/pii_scan.py` stops personal information from reaching the public repository. It complements `scripts/scan-secrets.ps1`, which looks for API keys and tokens. It is stdlib-only Python (no third-party code) and is ported unchanged, detection logic included, from the owner's other repositories.

## What it detects

- Social Security numbers (`NNN-NN-NNNN` format, and nine digits near the words "ssn" or "social").
- Payment card numbers that pass the Luhn check.
- Personal email addresses (gmail, yahoo, outlook, icloud and similar) and US phone numbers.
- Amazon order numbers, VINs, AWS access keys, and routing-plus-account number pairs.
- File names that contain any of the above, and newly added `.pdf`, `.jpg`, `.png`, `.enc`, `.db` and `.sqlite` files outside the approved paths.
- Owner terms: your surname, street address, account endings and so on, compared as salted SHA-256 hashes (see below).

Output is masked. It prints the finding type, file, line, an id, and an excerpt with the match replaced by `[#]`. It never prints the value. Exit code 1 means at least one finding.

## When it runs

| Hook | Command | Checks |
|---|---|---|
| pre-commit | `tools/pii_scan.py --staged` | added lines and file names in the staged diff |
| commit-msg | `tools/pii_scan.py --commit-msg FILE` | the commit message |
| pre-push | `tools/pii_scan.py --pre-push` | every commit in the pushed range, including messages |

Install the hooks once with `pwsh scripts/install-hooks.ps1`. The hooks look for `python`, then `py`, then `python3`. If none works, they print a warning and skip the scan (they do not fail the commit or push), the same way the pre-commit hook skips the format check without a .NET SDK. Install Python 3 to enable the scan.

You can also run it by hand: `python tools/pii_scan.py --range origin/master..HEAD` or `--history` (add `--report-only` to always exit 0).

## Adding your own terms

Owner terms live only in `.pii/terms.local.json`, which is git-ignored. The file holds salted hashes, so it contains no readable names or addresses, and the tool never prints a value. Plain text is never committed.

```
python tools/pii_terms_init.py add --type name            # prompts, input hidden
python tools/pii_terms_init.py add --type address
python tools/pii_terms_init.py add --type account-last4
python tools/pii_terms_init.py import terms.json          # plain-text file: delete it afterwards
python tools/pii_terms_init.py list
```

Types are `name`, `address`, `account-last4`, `plate`, `serial`, `token` and `ssn`. Until you add terms, only the generic detectors run.

## Handling a false positive

1. Preferred: change the content so it no longer looks like personal data.
2. Approve one finding for this machine: `python tools/pii_terms_init.py allow <id>` (the id is in the scanner output). It is saved in the git-ignored `.pii/allowlist.local.json`.
3. Approve a generic value or path for everyone: edit `.pii-allowlist.json` (`values`, `skip_content_paths`, `binary_fixture_paths`). Keep it to non-personal values. Currently only the standard test card and SSN numbers and the `reference_images/` screenshots (rendered from deliberately fake sample data) are listed.
4. Last resort for a confirmed false positive: `git commit --no-verify` or `git push --no-verify`. This skips every local hook, so use it sparingly.

If a finding is already in a commit that has not been pushed, fix it before pushing (amend or rebase). The pre-push scan reads the commit contents, not just the latest state.

## Known limitation

A personal email address already exists in the committed history in `tests/EmergencyArchive.UI.Tests/CredentialCardLayoutTests.cs`. Only new changes are scanned, so it does not block anything unless that line is edited.