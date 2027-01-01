# Emergency Archive — User Guide

This is the friendly, no-jargon guide to setting up and using your Emergency
Archive. You do **not** need to know anything about programming.

**What this is:** an app that runs from a USB stick and keeps your important
documents (IDs, insurance, wills, medical, financial) locked with one password,
so you — or your family in an emergency — can search and open them on any
Windows computer. No internet, no accounts, nothing installed on the computer.

<!-- IMAGE: The unlocked archive showing the search box and a list of documents grouped by folder. A friendly "hero" shot of the main screen. -->
![The Emergency Archive main screen](../reference_images/hero-main-screen.png)

> **Two kinds of people use this guide:**
> - **The owner** sets the archive up and adds documents (Parts 1–5), then
>   backs it up ([Part 8](#part-8--back-up-your-archive)).
> - **Anyone in an emergency** just needs the five steps right below.

---

## In an emergency — read this first

If someone gave you this USB stick and you just need to find a document, that
is all five of these steps:

1. **Plug the stick** into a Windows (or Linux) computer, ideally one you trust.
2. **Open the stick** and double-click **`START-WINDOWS.exe`**
   (on Linux, run `./START-LINUX` in a terminal in that folder).
3. **Type the password** and click **UNLOCK**. If you do not have it, the app
   cannot reset it, but the people who prepared this stick usually left a way
   to find it. Try these in order:
   - Read the letter that came with the stick. It should say where the
     password is kept (a paper, or a password manager).
   - Ask the lawyer, or the person named on the outside of the envelope.
   - Look in the safe or safe-deposit box, or wherever the family keeps
     important papers.
   - Look for a sealed envelope marked "Password" (see the card in
     [Part 8](#part-8--back-up-your-archive)).
4. **Search** for what you need, then **OPEN** it to view or **EXPORT / COPY**
   to save a copy.
5. **Click LOCK** (or close the window) when you are finished, before unplugging.

That is the whole emergency flow. [Part 6](#part-6--find-a-document-emergency-use)
has the same steps with pictures and a few tips. Everything else in this guide
is for the **owner** setting the archive up.

---

## Part 1 — Get a USB stick ready

- Almost any USB stick works. We suggest **8 GB or larger** so there is room
  for the app and your documents (a rule of thumb; the app does not enforce a
  size). A 32 GB stick is ideal.
- Plan on **two sticks** in the end: one to use and one as a backup. See
  [Part 8](#part-8--back-up-your-archive).
- The stick should be formatted as **exFAT** (this is the most common format and
  works on Windows, Linux, and macOS). Most new sticks already are.
- Individual files must be **smaller than 2 GB** (2 GiB = 2,147,483,648 bytes)
  — a safety limit, and far more than scanned documents or photos need. A
  file that is that size exactly, or larger, is not added. The app tells you
  which file was skipped and why.

To check or set the format on Windows: open **This PC**, right-click the USB
drive, choose **Format…**, set **File system** to **exFAT**, and click Start.
Formatting **erases the stick**, so use an empty one or copy anything off first.

<!-- IMAGE: Windows "Format" dialog for a USB drive with the File system dropdown set to exFAT. -->
![The Windows Format dialog with File system set to exFAT](../reference_images/format-usb-exfat.png)

> Tip: note the **drive letter** Windows gives the stick (for example `D:` or
> `E:`). You will use it in the next step.

---

## Part 2 — Download the app

1. Go to the project's **Releases** page on GitHub.
2. Under the latest release, download the package for your computer:
   - **Windows:** `EmergencyArchive-<version>-windows.zip`
   - **Linux:** `EmergencyArchive-<version>-linux.zip`

<!-- IMAGE: GitHub Releases page with the latest release's downloadable .zip assets (windows and linux) highlighted. -->
![The GitHub Releases page with the Assets list expanded](../reference_images/github-download-release.png)

> If you are not sure where the Releases page is, look on the project's main
> page for a link that says **Releases** on the right-hand side. Nothing gets
> installed on the computer — the whole app lives in this ZIP.

---

## Part 3 — Put the app on the stick

1. Open the `.zip` you downloaded (double-click it).
2. Copy everything inside it onto the **top level** of your USB stick — so the
   stick ends up with a file named **`START-WINDOWS.exe`** and folders like
   `app`, `vault`, and `public`.

<!-- IMAGE: File Explorer showing the USB drive contents after copying: START-WINDOWS.exe at the top level alongside app/ vault/ public/ folders. -->
![The USB stick after copying the app onto it](../reference_images/drive-contents-after-copy.png)

That is the whole "install." Nothing goes onto the computer itself — everything
lives on the stick.

---

## Part 4 — First launch: create your password

1. Open the USB stick in File Explorer and **double-click `START-WINDOWS.exe`**.

   <!-- IMAGE: Windows SmartScreen "Windows protected your PC" dialog, with the "More info" link and then the "Run anyway" button indicated. -->
   ![Windows SmartScreen "Windows protected your PC" dialog showing START-WINDOWS.exe, Unknown publisher, and the Run anyway button](../reference_images/windows-smartscreen-run-anyway.png)

   > **If Windows shows a blue "Windows protected your PC" warning:** this is
   > normal for an app downloaded from the internet. Click **More info**, then
   > **Run anyway**. (The app is safe; Windows simply doesn't recognise the
   > publisher.)

2. Because the stick has no archive yet, you'll see the **CREATE YOUR ARCHIVE**
   screen. Type a password twice and click **CREATE ARCHIVE**.

   <!-- IMAGE: The CREATE YOUR ARCHIVE screen with the new-password and repeat-password boxes and the CREATE ARCHIVE button. -->
   ![The Create Your Archive screen](../reference_images/create-archive-screen.png)

> **Choosing a good password (this matters):**
> - Use at least **12 characters**. Four or five random words like
>   `river-copper-morning-lantern` are strong and easy to remember.
> - **There is no password reset.** If the password is lost, the documents
>   cannot be recovered. Store it somewhere safe (a password manager, or paper
>   in a secure place) and never keep it written on or with the stick.
> - **Write it on paper for the person who will need it.** Write the master
>   password on paper, seal it in an envelope, and give it to the person or
>   lawyer named in your letter. Keep it separate from the stick. Use the
>   card in [Part 8](#part-8--back-up-your-archive) to say where it is.
> - After you click CREATE ARCHIVE the app asks: *Who can find this password if
>   something happens to you? Write it in your letter.* Answer it in the family
>   letter ([Part 5](#1-write-a-letter-for-your-family-estate-planning)).

---

## Before you add anything — what to gather

> **A note from the owner, to the person who opens this one day:**
>
> If you are reading this, something has happened, and I am sorry. I made this
> archive so that you would not have to search through drawers, mail and old
> phones while you are grieving. I put the important things in one place,
> behind one password, and I did it ahead of time. I did it while I was well,
> while I still knew where everything was, and while I could still choose the
> words. Later, no one would have been able to ask me. Take your time. You do
> not have to do everything today. Start at the top of the list, and go only
> as far as you need.

If you are the owner, that note is the reason for this section. The best time
to gather these things is **now**, before anyone needs them. You know where the
papers are, and you can still make a phone call to find a number. A few quiet
hours this week can spare someone you love weeks of searching.

You do not need to finish in one sitting, and you do not need everything. Add
what you can. A partial archive is far better than none.

The list below follows the same **categories** you will see in the app's
category drop-down in Part 5. It starts with what your family will need
first. Under each one is a short reason it matters.

### 1. Emergency

*Why it matters: when you do not know who to call first, a short list of names
and numbers is the kindest thing waiting for you.*

- People to call first: close family, a close friend, a neighbor.
- Your lawyer, accountant, financial adviser, doctor, and clergy or
  celebrant, if you have them.
- Your employer or business partner, if someone needs to tell them.
- Who should care for pets or anyone who depends on you, and what they need
  (food, medicine, vet).
- Where things are kept: a home safe, a safe-deposit box, original papers,
  spare keys. Say where, and say where the key or code is.

### 2. Legal

*Why it matters: a will or trust is far easier to act on when you can see it
and know where the signed original is kept.*

- Your will or trust, and a note of where the signed original is.
- Powers of attorney.
- Your wishes for a funeral or memorial, and whether you want burial or
  cremation. Add any plans you have already paid for.
- Any divorce papers, prenuptial agreements or court orders.

### 3. Medical

*Why it matters: doctors and care teams ask about wishes and medicines early,
and you should not have to guess.*

- Your health care directive or living will, and who speaks for you.
- A list of your medicines, allergies and conditions.
- Names and numbers of your doctors.
- Any organ donation wishes.

### 4. Identity

*Why it matters: almost every first call, from the funeral home to the bank,
asks for identity details you may not have at hand.*

- Birth certificate and Social Security number (or the equivalent where you
  live).
- Passport and driver's license details.
- Marriage certificate, and military discharge papers if they apply.

### 5. Insurance

*Why it matters: a policy you do not know exists can go unclaimed, so the
company name and policy number are worth writing down.*

- Life insurance, with the company, policy number and who benefits.
- Health, home, car and long-term care policies.
- Pension, annuity and employer benefit papers.

### 6. Financial

*Why it matters: knowing which accounts exist lets you pay what is due and stop
what is not needed, without searching through mail.*

- Bank accounts, retirement accounts and investments, with the institution
  name. **For each account, record the website address, the user name and the
  password in the password manager**
  ([Part 5, step 3](#3-record-your-logins-password-manager)). A scanned
  statement is a backup, not a replacement: without the login, your family has
  a statement but no way in.
- Loans, mortgages and credit cards.
- Recent tax returns.
- Bills that come out automatically, and subscriptions you would want
  stopped.

### 7. Property

*Why it matters: deeds, titles and the place where spare keys and originals
are kept spare you a long search later.*

- Deed or lease for your home.
- Car titles and registration.
- Papers for anything else of value: land, a boat, a storage unit, valuables.
- Keys, and where the spares are.

### 8. Family

*Why it matters: personal notes, family records and the names of people to tell
are what no office can give you.*

- A personal letter, in your own words. The letter in
  [Part 5](#1-write-a-letter-for-your-family-estate-planning) is a good home
  for it.
- People who should be told, and how to reach them.
- Family records, and anything you want passed on.

### 9. Education

*Why it matters: diplomas, licenses and student-loan papers are seldom urgent,
but they can matter for benefits and loan questions later.*

- Diplomas, professional licenses and certificates.
- Student-loan papers.

### 10. Other

*Why it matters: if something matters but fits nowhere else, put it here so
it is not lost.*

- Anything you want your family to have that does not belong above.

### Things the app has no folder for yet

Your family will probably need a few more things. The app has no category for
them today, so put each one in the closest folder and say so in your letter:

- **Phone, computer and email access.** Include the passcodes that unlock your
  devices, and the backup codes for two-step sign-in. Without them, a family
  may be locked out of the phone that receives the codes. Put them in the
  built-in password manager ([Part 7](#part-7--bonus-the-built-in-password-manager))
  or in a note under **Emergency**.
- **Funeral and final wishes.** File them under **Legal** or **Emergency**.
- **Pets and dependents.** File them under **Family** or **Emergency**.
- **Who to call.** A plain list under **Emergency** works well.

### A gentle way to begin

1. Open **Emergency** first. Add the names and numbers.
2. Add your will, directive and insurance. These are the ones most often
   missed.
3. Come back over the next weeks and add the rest, in any order.
4. Tell one trusted person that the archive exists and where the password is
   kept. Do not store the password with the stick.

When you are ready to add things, go on to [Part 5](#part-5--add-your-documents-and-write-a-family-letter).

---
## Part 5 — Add your documents and write a family letter

After creating the archive, the app opens in **Setup**. (You can always get
back here later by unlocking and clicking **SETUP**.)

<!-- IMAGE: The Setup screen showing the numbered cards: 1 Estate Planning, 2 Your Documents, 3 Manage Documents, 4 Maintenance, 5 Security, 6 Password Manager. -->
![The Setup screen with its numbered cards](../reference_images/setup-overview.png)

### 1. Write a letter for your family (Estate Planning)

The first card is a plain-language **letter** for whoever opens this stick in an
emergency — how to search, where things are, and who to call. A starter letter
is already filled in; edit it however you like, then click **SAVE LETTER**.

<!-- IMAGE: The Estate Planning card with the editable letter text box and the SAVE LETTER button. -->
![Editing the family letter](../reference_images/estate-planning-letter.png)

### 2. Add your documents

In the **Your documents** card you have two easy options:

- **Add individual files** — pick a category (Identity, Financial, Insurance,
  Property, Legal, Medical, Education, Emergency, Family, Other), click **ADD FILE(S)…**, and choose one or
  more files. They are added right away.
- **Import whole folders** — click **ADD FOLDER…** to point at a folder on your
  computer, then **IMPORT / UPDATE ARCHIVE** to bring everything in.

<!-- IMAGE: The Your Documents card showing the category dropdown, ADD FILE(S) button, and the folder-import area. -->
![Adding documents to the archive](../reference_images/add-documents.png)

Your documents are searchable the moment you add them.

### 3. Record your logins (password manager)
Do this alongside adding documents, not after. For every account your family
would need (bank, credit card, email, phone, insurance, utilities), record
**three things**: the **website address**, the **user name**, and the
**password**. A scanned statement proves the account exists. The login is what
lets someone act on it.
1. In **Setup**, open the **6 - PASSWORD MANAGER** card and click **OPEN PASSWORD
   MANAGER**, then add an entry.
2. Fill in the site, user name and password. Use one entry per account.
3. Save the entry. It is stored encrypted inside the archive, protected by the
   same master password.
Worked example (made-up values only, never use these):
| Field | Example |
|---|---|
| Site | https://bank.example.com |
| User name | jane.doe@example.org |
| Password | (the real password for that site, typed or pasted by you) |
| Note (optional) | Joint checking. Statements are in Financial. |
More detail, including how to bring logins in from another password manager, is
in [Part 7](#part-7--bonus-the-built-in-password-manager).
### 4. Change or manage documents later (optional)

The **Manage documents** card lists everything in the archive. Select a document
to **rename** it, **move** it to another category, **replace** it with a newer
file, or **delete** it.

<!-- IMAGE: The Manage Documents card with a document selected, showing the rename box, move dropdown, and REPLACE FILE / DELETE buttons. -->
![Managing existing documents](../reference_images/manage-documents.png)

### When you're done

Click **LOCK**, or just close the window. The archive locks immediately and the
password is forgotten. Always lock before unplugging the stick.

**Next:** make a backup copy of the stick. See
[Part 8](#part-8--back-up-your-archive).

---

## Part 6 — Find a document (emergency use)

This is all someone needs to know in an emergency:

1. **Plug the stick** into a Windows computer — ideally one you trust.
2. Open the stick and **double-click `START-WINDOWS.exe`**.
   On a **Linux** computer instead: open a terminal in the stick's folder and
   run `./START-LINUX` (if it is not executable yet, run `chmod +x START-LINUX`
   first). Everything below works the same.
3. **Type the password** and click **UNLOCK**.

   <!-- IMAGE: The password (unlock) screen with the single password box and UNLOCK button. -->
   ![The unlock screen](../reference_images/unlock-screen.png)

4. **Search.** Two ways:
   - **Type** to filter the list by file **name** as you go.
   - Press **ENTER** (or **SEARCH**) to also search **inside** the documents —
     so `home insurance` finds the policy even if those words are only in the
     document text. Results show a short excerpt and are grouped by folder.

   <!-- IMAGE: Search results for a query like "insurance" showing matching documents with text excerpts, grouped by folder. -->
   ![Searching inside the documents](../reference_images/search-results.png)

   > Content search works for PDF, text, Word, Excel, PowerPoint, and web pages.
   > Scanned pictures are found by their **name** only.

5. **Open or save a copy.** Select a document, then **OPEN** to view it, or
   **EXPORT / COPY** to save an unencrypted copy somewhere (for example, to
   print it).
6. **Lock when finished** (button or close the window).

### The 5-second pause is normal

After **every** password try, the app makes you wait **5 seconds** before the
next try, with a countdown. This is a deliberate protection against someone
guessing passwords. Enter the password carefully and wait for the countdown.

### A few emergency rules

- Opening the archive is **read-only** — you can't damage anything by looking.
- On a computer you don't trust, keep it brief: opening a document can leave
  traces on that computer.
- **Don't rename, move, or delete files on the stick** from File Explorer, and
  remove the stick only **after locking**.
- If this stick seems damaged or won't open, ask whether the owner kept a
  backup copy ([Part 8](#part-8--back-up-your-archive)). A copy opens with the
  same password.

---

## Part 7 — Bonus: the built-in password manager
(The basic steps are in [Part 5, step 3](#3-record-your-logins-password-manager).
Recording logins is part of the main flow. This part covers the extras.)

Setup also has a **6 · PASSWORD MANAGER** card. It keeps logins and other
credentials **encrypted inside the archive**, protected by the same password as
your documents — one unlock covers everything.

Click **OPEN PASSWORD MANAGER** to:

- **See your credentials** as cards, searchable by site or username. Secret
  values are hidden until you tap that value's **reveal** control, and every
  value has a **COPY** button so you never have to retype it. Copied secrets
  clear themselves from the clipboard after 30 seconds — but Windows
  clipboard **history** (Win+V) may still keep the earlier entry, so on a
  shared computer, disable clipboard history or paste-then-delete instead.
- **Add, edit, or delete** entries with the buttons on each card.
- **IMPORT** or **EXPORT** a KeePass `.kdbx` file, so credentials can move to
  or from KeePass, KeePassXC, and other KeePass-compatible apps (step by step
  below). The KeePass file has its **own password**, separate from your archive
  password.
- **CLEAR ALL** — removes every stored credential in one step (it asks first).
  Your archived **documents are not affected**. There is no undo.

### Move credentials from or to KeePass (.kdbx)

The buttons **IMPORT** and **EXPORT** are in the top-right of the password
manager, next to **ADD**.

**Import from KeePass or KeePassXC**

1. Click **IMPORT** and choose your `.kdbx` file (KeePass 2.x files, formats
   3.1 and 4.x, are supported).
2. Type the **KeePass file's own password** (the one you use to open it in
   KeePass) and click **CONTINUE** or press **Enter**. A thin progress bar
   shows while the file is opened; it can take a few seconds because KeePass
   files are deliberately slow to unlock.
3. The entries are added to your credentials and the summary line shows how
   many were imported. Importing the same file twice adds the entries twice, so
   delete duplicates by hand if that happens.

What carries over: title (as the site), user name, password, URL, notes, and
any custom fields. KeePass folders are flattened into one list, and file
attachments and key files are **not** imported. Only
password-protected files are supported.

**Export to a KeePass file**

1. Click **EXPORT**, choose where to save, and keep the suggested name
   `credentials.kdbx` or pick your own.
2. Type a **new password for the exported file** and click **CONTINUE** or press
   **Enter**. There is no second box to confirm it, so type it carefully, and
   write it down: the file cannot be opened without it.
3. Open the saved `.kdbx` in KeePass or KeePassXC with that password.

> **Important:** an exported `.kdbx` file leaves the encrypted archive. Anyone
> who gets the file and its password can read every credential in it. Save it
> only where you mean to (for example straight onto a different encrypted
> drive), use a long, unique password, and delete it when you are done. The
> app asks for the password to protect the file, but it cannot protect the
> file after it has been saved.

If a message appears instead:

- *Wrong password for the KeePass file.* Try again. Nothing was changed.
- *That file is not a supported KeePass database.* The file is damaged, is not
  a `.kdbx`, or uses a newer or unusual KeePass feature.
- *That KeePass file is too large to import (512 MB limit).* Choose a smaller
  file.

Close the password manager to return to Setup. Everything it stores lives
inside the encrypted vault — nothing is written in the clear on the stick, and
the activity log records that an action happened, never a secret value.

<!-- IMAGE: The password manager viewer: search box, credential cards with hidden values, reveal toggles, and COPY buttons. -->
![The password manager](../reference_images/password-manager.png)

---

## Part 8 — Back up your archive

One stick is a **single point of failure**. If it is lost, dropped, stolen, or
simply wears out, the archive is gone. A backup is just a second stick with the
same contents. It takes about ten minutes.

### 1. What to back up: the whole stick
Everything lives in one encrypted vault, so you do not pick individual files.
You back up the **whole stick**.

### 2. How to make a copy
1. Get a second stick and prepare it the same way as the first
   ([Parts 1–3](#part-1--get-a-usb-stick-ready)).
2. Plug in **both** sticks. In **File Explorer**, open the first stick, select
   **everything** on it (`app\`, `vault\`, `public\`, the START launchers, and
   the small marker file), and copy it onto the second stick. Replace anything
   that is already there.
3. Eject both sticks.

The copy works on its own and opens with the **same one password**. Do this
again after every big round of adding documents.

### 3. How many, and where
- Keep **at least two sticks**, in **different places**. For example, one at
  home and one at a trusted relative's house or in a safe-deposit box. Then one
  fire, flood, or theft cannot take both.
- The archive is encrypted and uses no accounts, so a copy left at a relative's
  is safe. Without the password it cannot be opened.

### 4. Keep the copies in step
After you add or change documents on one stick, copy it onto the others again so
they do not drift apart. To see which copy is newest, either:
- open each stick and read the **revision** number on the Setup screen. A
  higher number means a newer copy; or
- run `VaultCli replicas <first-drive>\vault <second-drive>\vault` (a helper
  can do this for you). It asks for the password once and tells you which copy
  is newest, and whether the two have gone different ways.

### 5. The password is the other half of the backup
A perfect copy of the stick is useless without the password, and there is **no
reset**. Store the password **separately** from the sticks, for example in a
password manager or on paper in a safe. Make sure at least one trusted person
can find it in an emergency. The family letter in
[Part 5](#1-write-a-letter-for-your-family-estate-planning) is the right place
to say where it is kept (write where to look, not the password itself).
**Owner step:** write the master password on paper, seal it in an envelope, and
give it to the person or lawyer named in your letter. Keep it separate from the
stick and from the backup copies. Then fill in and print the card below, and
put it where your family will find it (with the letter, or in the same safe).
#### Printable card: where the password is kept
Copy this text into a document, fill it in, and print it. It does not contain
the password itself.
```
WHERE THE EMERGENCY ARCHIVE PASSWORD IS KEPT
--------------------------------------------
Date written: ____________________
The USB stick is kept: ____________________________________
A backup copy of the stick is at: _________________________
The password is written on paper, sealed in an envelope.
The envelope is held by (name and phone): _________________
    or at (safe / safe-deposit box / lawyer): _____________
A second person who knows where it is: ____________________
Also see the letter inside the archive (Setup, card 1).
If the password cannot be found, do not guess. Ask the
people named above first.
```

### 6. What not to do
- Don't rely on a single stick.
- Don't keep all your copies in the same drawer or the same building.
- Don't write the password on a stick or store it with one.

---
## Troubleshooting

| What you see | What it means | What to do |
|---|---|---|
| Blue "Windows protected your PC" warning | Windows doesn't recognise the app's publisher (normal for internet downloads). | Click **More info** → **Run anyway**. |
| The app opens to **CREATE YOUR ARCHIVE** | The stick has no archive yet (first use). | Set a password and click CREATE ARCHIVE. This is expected. |
| *Unable to unlock archive. Check the password…* | Wrong password. | Try again carefully after the 5-second wait. There is **no** password recovery in the app. If the password is lost, see the steps under "In an emergency" (letter, lawyer or named person, safe). |
| *This archive is already open on this computer. Close the other Emergency Archive window first.* | The archive is already unlocked in another Emergency Archive window on this PC — a built-in guard stops two copies from writing at the same time. | Close the other Emergency Archive window, then unlock again. This never appears when the stick is used on a different computer. |
| *Archive integrity problem detected. Do not modify this USB.* | The archive on the stick may be damaged. | Don't write to the stick. Use your backup copy of the stick ([Part 8](#part-8--back-up-your-archive)) if you have one, or see `public\RECOVERY-INSTRUCTIONS.txt` on the drive. |
| *Wrong password for the KeePass file.* | The password you typed is not the KeePass file's own password (it is not your archive password). | Try again. Nothing was changed. See [Part 7](#part-7--bonus-the-built-in-password-manager). |
| *No documents were added. Not added: Will-scan.pdf (larger than the 2 GB limit).* (or *...could not be read; it may be open in another program or protected*, or *...file not found*) | The named file was skipped and the reason is shown next to its name. Files must be smaller than 2 GB. A file of exactly 2 GB is also too large. | Too large: shrink or split the file, then add it again. Could not be read: close the program that has it open, copy it to your Desktop, then add it again. Not found: pick the file again. |
| A search finds nothing you expected | The search index may need rebuilding. | In **Setup → Maintenance**, click **REBUILD SEARCH INDEX**. Your documents are safe. |

---

## A note for the future

Even if this app someday stops working, your documents are **not** locked to it.
They're stored in a well-known open-source encrypted format (Cryptomator), and
the file `public\RECOVERY-INSTRUCTIONS.txt` on the stick explains how a
tech-savvy helper can open them with free software, using only your password.

---

*Setting a drive up from the command line, or resetting one to start over?*
See [FIRST-USE.md](FIRST-USE.md). *Building the code?* See the
[README](../README.md).
