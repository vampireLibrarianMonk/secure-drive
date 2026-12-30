# Wargame notes: "What to gather"

## Authoritative category source
- File: `src/EmergencyArchive.Core/DocumentCategories.cs`
- Symbol: `DocumentCategories.Default` (`IReadOnlyList<string>`)
- Reached by the setup dropdown through `SetupViewModel.ImportCategories` (`src/EmergencyArchive.UI/SetupViewModel.AddFiles.cs`), bound in `MainWindow.axaml` (the ComboBoxes at the add-file and move-document cards).
- Exact list, in code order: Identity, Financial, Insurance, Property, Legal, Medical, Education, Emergency, Family, Other.
- Not authoritative, only a subset: `SetupViewModel.RecommendedFolders` (`SetupViewModel.Estate.cs`) lists 7 (Identity, Financial, Insurance, Property, Legal, Medical, Family). docs/USER-GUIDE.md Part 5 also names only those 7. The guide should name all 10 from `DocumentCategories.Default`. Possible drift to tidy later, not touched here.

## Survivor-first order (chosen)
1. Emergency  2. Legal  3. Medical  4. Identity  5. Insurance  6. Financial  7. Property  8. Family  9. Education  10. Other

Reasoning: the first hours need who to call and what was wanted (Emergency, Legal, Medical). Next come proof and money that unlock the first tasks (Identity, Insurance, Financial). Property, Family, Education and Other are real but rarely urgent at 2 a.m.

## Per-category 2 a.m. scenario, verdict, why-note
| Category | Scenario | Verdict | One-sentence why note |
|---|---|---|---|
| Emergency | I need to know who to call and where things are right now. | Keep | When you do not know who to call first, a short list of names and numbers is the kindest thing waiting for you. |
| Legal | Is there a will? Who is in charge? Where is the original? | Keep | A will or trust is far easier to act on when you can see it and know where the signed original is kept. |
| Medical | The hospital or care home asks what he or she wanted. | Keep | Doctors and care teams ask about wishes and medicines early, and you should not have to guess. |
| Identity | The funeral home and agencies want proof of who they were. | Keep | Nearly every first call, from the funeral home to the bank, asks for identity details you may not have at hand. |
| Insurance | Is there a policy to claim, and with whom? | Keep | A policy you do not know exists can go unclaimed, so the company name and policy number are worth writing down. |
| Financial | What accounts, bills and debts are there? | Keep | Knowing which accounts exist lets you pay what is due and stop what is not needed, without searching through mail. |
| Property | Who owns the house and car, and where are the keys and papers? | Keep | Deeds, titles and the place where spare keys and originals are kept spare you a long search later. |
| Family | Who needs to be told, and what did they want me to know? | Keep | Personal notes, family records and the names of people to tell are what no office can give you. |
| Education | Not needed at 2 a.m. | Keep, last tier | Diplomas, licenses and student-loan papers are seldom urgent, but they can matter for benefits and loan questions later. |
| Other | Something does not fit anywhere. | Keep | If something matters but fits nowhere, put it here so it is not lost. |

No app category dropped. Education and Other survive only as low-priority, because the app offers them and a survivor browsing sees them.

## Cover-down gaps (docs cover now; Phase-2 BACKLOG items; no app code this task)
1. Final wishes and funeral plans. Scenario: the funeral home asks for wishes at 2 a.m., and the nearest fit is Emergency or Legal, which a survivor may not check. Recommend category "Final wishes" (or "Funeral and final wishes").
2. Digital accounts and devices (phone/computer passcodes, email, two-step recovery codes, subscriptions, online accounts). Scenario: the survivor cannot get into the phone that receives the codes. The built-in password manager (Part 7) covers site logins but not device unlock or recovery codes. Recommend category "Digital life" plus a prompt to store recovery codes and device passcodes.
3. Where things are kept (safe, safe-deposit box, originals, spare keys, hidden valuables). Scenario: the survivor holds copies but cannot find the originals. Recommend a "Where to find things" note or category, with a guided prompt.
4. Key contacts (lawyer, accountant, financial adviser, employer, doctor, clergy, close friends to notify). Emergency can hold a note, but a structured contact list would help. Recommend a "People to call" guided entry with name, role, phone.
5. Pets and dependents (who cares for them, vet, medicines, schedules). Scenario: the animals need feeding tonight. Recommend category "Pets and dependents" or fold it into "Family" with a prompt.
6. Subscriptions and automatic payments. Scenario: bills keep charging. Currently filed under Financial; a prompt would suffice, not a new category.

Gaps 1-5 are the Phase-2 candidates for new categories or guided prompts. Gap 6 is a prompt only. The app extension direction from the user: let owners add in any order, with a friendly done / not-done indicator per category.
