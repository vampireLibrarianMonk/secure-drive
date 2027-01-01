# Emergency Archive: Security Reference White Paper

**Status:** living reference. **Citations last verified:** 1 Jan 2027 (log: [.whitepaper-citations-check.md](.whitepaper-citations-check.md)).
**Audience:** anyone who wants to look up what a security term, acronym, standard or algorithm in this project means, and why it was chosen.

This paper is a glossary and a map. It defines terms, names the standards the app relies on, says which primitive defends which threat, and links out for depth. It does not repeat the detailed material in the other security documents:

| For depth on | Read |
|---|---|
| The vault format decision, exact byte layout, KDBX codec | [CRYPTOGRAPHY.md](CRYPTOGRAPHY.md) |
| A plain-language tour of the protections | [SECURITY-OVERVIEW.md](SECURITY-OVERVIEW.md) |
| What is and is not protected, attacker assumptions | [THREAT-MODEL.md](THREAT-MODEL.md) |
| Review rounds, findings, residual risk | [SECURITY-REVIEW.md](SECURITY-REVIEW.md) |
| Hardening checklist, SBOM, supply chain, test counts | [HARDENING.md](HARDENING.md) |
| Personal-data scanning in git hooks | [PII-SCANNING.md](PII-SCANNING.md) |

Citations are in MLA style, in the paragraph, and resolve to the Works Cited list at the end. Statements about what the app does are taken from the source code (paths are given in backticks) and are not cited, because the code is the authority. Where this paper found a difference between the code and another document, section 9 records it.

## 1. Scope and honest posture

Emergency Archive is an offline, single-password, personal vault on a USB stick. There are no accounts, no server and no network protocol to attack. The realistic threats are a lost or stolen stick, a weak password, a hostile file opened by the app, and a computer that is already compromised. A nation-state adversary is outside the design target.

The cryptography is entirely **classical**: AES, HMAC, SHA-2, scrypt, Argon2id and ChaCha20. **The app is not post-quantum**, and it does not claim to be. Section 6 explains why that is a defensible choice for this threat model and what would change it. The project also has **no independent audit** (see [SECURITY-REVIEW.md](SECURITY-REVIEW.md)), so read everything here as design rationale, not as certification.

No new cryptographic algorithm is designed anywhere in the project. Two components are the project's own implementations of published specifications on top of BouncyCastle primitives, the RFC 5297 AES-SIV routine and the KDBX codec, and both are tested against published vectors ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)). The vault uses the published Cryptomator vault format 8, and the password-manager export uses the published KeePass KDBX 4 format ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)). The primitives come from the .NET base class library and the BouncyCastle library, which is MIT licensed ("About Bouncy Castle").

## 2. Threat model in plain terms

The full model is in [THREAT-MODEL.md](THREAT-MODEL.md). The table below maps each realistic threat to the mechanism that answers it, with the section of this paper that defines the mechanism.

| Threat | What an attacker does | Defence in this app | Section |
|---|---|---|---|
| Stick is lost or stolen | Copies the files and guesses passwords offline, bypassing the app | scrypt at about 1 GiB per guess, AES-256 content encryption, and a strong passphrase | 4.1, 4.2 |
| Weak password | Tries common passwords and leaked-password lists | Nothing in the code can repair a guessable password. Length and randomness are the defence | 3 |
| Tampering or bit rot | Flips bits, swaps files, downgrades settings | Per-chunk GCM tags, SIV tags, signed vault config, version MAC | 4.2, 4.3, 4.5 |
| Someone reads names and folder layout | Inspects file names on the stick | AES-SIV name encryption and hashed flat directories. File count and sizes stay visible | 4.3 |
| Stolen exported `.kdbx` file | Attacks the export offline | Argon2id (1 GiB, 4 passes), AES-256-CBC, HMAC-SHA-256 | 4.4 |
| Hostile import file or document | Sends parameters or structure that exhaust CPU or memory | Caps enforced before the expensive step; DTD processing disabled | 5.1 |
| Timing measurement of comparisons | Measures how long a check takes | Fixed-time comparison for MACs and signatures | 5.2 |
| Tampered download | Swaps the release package | SHA-256 checksums and a build-provenance attestation | 5.3 |
| Personal data or secrets pushed to a public repo | Reads the public repository | Secret scanner and PII scanner in hooks and CI | 5.4 |
| Malware or keylogger on the host | Captures the password as it is typed | **Not defended.** Use a trusted computer | 1 |

## 3. Passwords, entropy and guessing

The password is the only secret. Every mechanism in section 4 is a way to make each guess expensive, but none of them can make a guessable password safe.

**Entropy** measures unpredictability. If a secret is one of 2^n equally likely values, it carries n bits, and an attacker must try about half of them on average; if some values are more likely, an attacker tries those first and the effective strength drops (Eastlake et al., sec. 2). A passphrase of *k* words picked uniformly at random from a list of 2,048 words carries 11*k* bits (2^11 = 2,048), so five words carry 55 bits. The same arithmetic does not apply to human-chosen phrases. NIST notes that estimating entropy for user-chosen passwords is challenging, so its current guidance leans on length and a blocklist of common values instead (National Institute of Standards and Technology [NIST], *SP 800-63B-4*, App. A).

**Brute force** tries every candidate. A **dictionary attack** tries likely candidates first, such as common words and passwords from earlier breaches. NIST states that passwords that are too short yield to both, and that offline attackers, who face no rate limit, compute "many billions of hashes per second" against weak storage, which is why offline-resistant passwords must be far stronger than online ones (NIST, *SP 800-63B-4*, App. A). The app's 5-second pause between attempts is a user-interface courtesy only. An attacker with the stick skips the app and attacks the key derivation directly ([THREAT-MODEL.md](THREAT-MODEL.md)).

For single-factor use, NIST requires at least 15 characters, asks for support of at least 64, and recommends against composition rules such as "one symbol and one digit" (NIST, *SP 800-63B-4*, sec. 3.1.1.2). This matches the project's advice to use a long random passphrase.

## 4. The primitives, what they are and why each was chosen

Each entry states what the primitive does in plain words, its standard, where the app uses it, and the reason for choosing it for this app.

### 4.1 scrypt (password to key)

**What it does.** A **key derivation function (KDF)** turns a password into a fixed-size cryptographic key. scrypt is a password-based KDF designed so that each guess needs a large amount of memory, which reduces the advantage of custom parallel hardware (Percival and Josefsson, sec. 1). ROMix, its core, is proven sequentially memory-hard under the random-oracle model, provided Salsa20/8 has no shortcuts (Percival and Josefsson, sec. 14).

**Standard.** RFC 7914 (informational, IETF). It contains a test vector with N = 1,048,576 (2^20), r = 8, p = 1, which is the parameter set this app uses (Percival and Josefsson, sec. 12).

**In the app.** `VaultMasterkeyFile.cs`: `DefaultScryptCostParam = 1 << 20`, block size `r = 8`, `p = 1`, 32-byte output, 8-byte random salt, via BouncyCastle `SCrypt.Generate`. The output is the **key-encryption key (KEK)** that wraps the two vault master keys (section 4.5).

**Memory cost.** scryptROMix stores N blocks of 128 x r bytes (Percival and Josefsson, sec. 5). For N = 2^20 and r = 8 that is 2^20 x 1,024 bytes = 1 GiB. This is arithmetic from the published algorithm, and it agrees with [CRYPTOGRAPHY.md](CRYPTOGRAPHY.md).

**Why scrypt, and why these numbers.**
- Cryptomator's masterkey file format specifies scrypt for the KEK, so it is the only memory-hard option compatible with the chosen vault format. Argon2id would be the preferred choice, but it is not compatible with that format ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)). Cryptomator's published example uses `scryptCostParam` 32768 (2^15) with block size 8 (Cryptomator, "Security Architecture"), so the app's setting is 32 times that published example.
- OWASP's minimum scrypt setting when Argon2id is unavailable is N = 2^17, r = 8, p = 1 (OWASP, "Password Storage"), so 2^20 is 8 times that minimum. OWASP's "under one second per hash" rule of thumb is written for servers that verify many logins (OWASP, "Password Storage"); a single desktop unlock can tolerate a longer pause.
- The threat is offline guessing after theft. Memory per guess is the quantity that limits an attacker's parallel hardware (Percival and Josefsson, sec. 1), and the user pays for it only once per unlock.
- Trade-off: unlocking needs about 1 GiB of free RAM, and the app has no setting that lowers the cost ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)). RFC 7914 warns that systems should guard against denial of service from unreasonably large parameters (Percival and Josefsson, sec. 14); see section 5.1 for how the KDBX importer does this.

### 4.2 AES-256 and AES-GCM (file contents)

**AES** (Advanced Encryption Standard) is a block cipher that encrypts 128-bit blocks under a 128-, 192- or 256-bit key. It is specified in FIPS 197 (NIST, *FIPS 197*); the key sizes are listed in (Grassl et al., abstract). This app uses 256-bit AES keys. A block cipher alone is only a building block. A **mode of operation** says how to use it on long data.

**GCM** (Galois/Counter Mode) is a mode that provides **authenticated encryption with associated data (AEAD)**: it hides the data and also produces a tag that detects changes to the data and to extra "associated" data that is sent in the clear (NIST, *SP 800-38D*). **AAD** is that associated data.

**In the app.** `VaultContent.cs`. The file is split into 32 KiB chunks. Each chunk uses a fresh random 12-byte nonce, a 16-byte GCM tag, and AAD made of the chunk number and the file header nonce. The AAD stops an attacker from reordering chunks or moving a chunk to another file (Cryptomator, "Vault Cryptography"). The header holds a random per-file 32-byte content key, wrapped by GCM under the vault encryption master key (Cryptomator, "Vault Cryptography").

**Why.** Cryptomator format 8 offers two cipher combinations, `SIV_GCM` and `SIV_CTRMAC`, and the app writes `SIV_GCM` (`VaultConfigFile.cs`; Cryptomator, "Security Architecture"). GCM is a NIST-specified AEAD (NIST, *SP 800-38D*), it detects tampering on every chunk, and it is implemented in the .NET library, which keeps hand-written cryptography out of the hot path. NIST's own post-quantum submission guidance suggests "AES256-GCM with a random IV" as a default authenticated-encryption choice (NIST, "Post-Quantum Cryptography FAQs").

**IV and nonce.** An **initialisation vector (IV)** or **nonce** ("number used once") is a per-message value that makes identical plaintexts encrypt differently. RFC 5297 describes a nonce as "a number used once" (Harkins, sec. 1.1). The app generates all nonces with the .NET cryptographic random generator.

### 4.3 AES-SIV (names and directory IDs)

**What it does.** SIV (Synthetic Initialization Vector) is a mode of operation that supports **deterministic authenticated encryption**: the same input under the same key and associated data always produces the same output, and the result is authenticated (Harkins, abstract, sec. 4). It has two parts: **S2V**, a pseudo-random function built on **CMAC** (a block-cipher-based MAC), and **CTR**, AES in counter mode (Harkins, sec. 1.1). The design was published by Rogaway and Shrimpton, who introduced deterministic authenticated encryption as the right goal for key wrapping (Rogaway and Shrimpton, abstract). **AES-CTR** is therefore used in this app inside AES-SIV only. It does not encrypt file contents (see section 9, item 1).

**Standard.** RFC 5297 (informational), with AES-CMAC from NIST SP 800-38B (NIST, *SP 800-38B*) and CTR from SP 800-38A (NIST, *SP 800-38A*). The RFC defines keyed variants whose key is split in half, one half for S2V and one for CTR (Harkins, sec. 2).

**In the app.** `Rfc5297Siv.cs`, used by `VaultNames.cs`. The key is the 64-byte concatenation of the encryption master key and the MAC master key (`VaultPrimitives.CombineKeys`), so each half is a 256-bit AES key. Names are normalised to Unicode NFC (Unicode Consortium, sec. 1.2), encrypted with the parent directory's ID as associated data, and base64url-encoded with a `.c9r` suffix (Cryptomator, "Vault Cryptography"). Using the parent ID as associated data prevents an undetected move of a file between directories (Cryptomator, "Vault Cryptography"). The implementation is checked against the RFC 5297 appendix A.1 vectors ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)).

**Why deterministic.** The vault must find "report.pdf" again from its name alone, so name encryption cannot use a random nonce. A deterministic scheme is the correct tool for that job, and SIV is the published construction for it (Rogaway and Shrimpton, abstract). The price is that two identical names in the same directory give identical ciphertexts, so equality of names within a directory is visible ([THREAT-MODEL.md](THREAT-MODEL.md), [HARDENING.md](HARDENING.md)).

**Directory paths** use SHA-1 of the encrypted directory ID only "to get a uniform length" (Cryptomator, "Vault Cryptography"). The code also applies SHA-1 to the ciphertext name to build the `.c9s` directory used for long names (`VaultNames.cs`). SHA-1 is used in both places as a shortening function, not for authentication or signatures, so the well-known weaknesses of SHA-1 as a signature hash are not the relevant concern. This is the project's reading of the format, not a claim made by the format's documentation.

### 4.4 Argon2id, AES-256-CBC and ChaCha20 (the KeePass export)

The password manager keeps credentials inside the vault. A **KDBX** file (KeePass database) is an export and import format only ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)). The codec in `src/EmergencyArchive.Crypto/Kdbx/` writes KDBX 4.

**Argon2id.** Argon2 is a memory-hard function, winner of the Password Hashing Competition ("KDBX 4"). It has three variants. Argon2d uses data-dependent memory access, Argon2i uses data-independent access, and Argon2id works as Argon2i for the first half of the first pass and as Argon2d afterwards, giving both side-channel resistance and brute-force cost savings from time-memory trade-offs (Biryukov et al., sec. 1). RFC 9106 requires Argon2id support and recommends it when side-channel attacks are a viable threat or the user is uncertain (Biryukov et al., sec. 1, sec. 4). In the app, `KdbxCrypto.Argon2` uses BouncyCastle Argon2id, version 0x13 (1.3), a 32-byte output and a 32-byte random salt. The export cost is pinned in `KdbxCredentialMapper.ExportArgon2Cost` at 1 GiB of memory, 4 passes, 1 lane.

*Why.* KDBX 4 is the KeePass format that supports Argon2 ("KDBX 4"). The export is a second copy of the secrets outside the vault, so it must not be the weakest link. The project matches the archive's memory posture for it, and the default library cost (64 MiB, 2 passes) is overridden (`Kdbx4Writer.cs`, `KdbxCredentialMapper.cs`). For scale, RFC 9106 names Argon2id with 4 lanes and 1 GiB of memory as an example for frontend server authentication, and Argon2id with 1 pass, 4 lanes and 2 GiB as its first general recommendation (Biryukov et al., sec. 4). The app's 1 GiB, 4 passes, 1 lane is in the same order of magnitude but is not one of the RFC's named settings.

**AES-256-CBC.** CBC (Cipher Block Chaining) is a confidentiality-only mode from NIST SP 800-38A (NIST, *SP 800-38A*). It hides data but does not detect changes by itself. KDBX 4 therefore adds an HMAC-SHA-256 over the ciphertext in blocks, an encrypt-then-MAC scheme, and an HMAC-SHA-256 over the header ("KDBX 4"). The app writes this structure (`Kdbx4Writer.cs`, `KdbxPayload.cs`) and checks the header and every block HMAC before decrypting, with fixed-time comparison.

*Why CBC.* It is the format's AES content option and it is available in the .NET library, so the writer needs no custom cipher. The source does not record a stronger reason. The KeePass page describes CBC as the block-cipher mode in KDBX files and relies on the encrypt-then-MAC layer for authenticity ("KDBX 4").

**ChaCha20.** A stream cipher from the Salsa20 family, with a 256-bit key and 96-bit nonce, specified in RFC 8439, which obsoletes RFC 7539 (Nir and Langley, abstract). KDBX 4 uses it to hide password fields inside the XML and as an optional file cipher ("KDBX 4"). In the app it protects the inner stream (`KdbxPayload.cs`, `KdbxCrypto.ChaCha20`); reading supports both AES-256-CBC and ChaCha20 files, and writing uses AES-256-CBC. Known-answer tests for ChaCha20 and Argon2 are in the suite ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)).

### 4.5 HMAC-SHA-256, SHA-256, AES Key Wrap and the signed vault config

**HMAC** is a construction that turns a hash function and a secret key into a **message authentication code (MAC)**, a value that only someone with the key can compute and that proves a message was not altered. Its strength depends on the underlying hash (Krawczyk et al., abstract, sec. 6). **SHA-256** is a member of the SHA-2 family in FIPS 180-4, whose digests "are used to detect whether messages have been changed" (NIST, *FIPS 180-4*).

**AES Key Wrap** (RFC 3394) encrypts key material under a **key-encryption key (KEK)** with built-in integrity checking (Schaad and Housley, sec. 1, sec. 2). The vault's two 256-bit master keys (one for encryption, one for MAC) are wrapped this way under the scrypt-derived KEK, and stored in `masterkey.cryptomator` (Cryptomator, "Security Architecture"). A wrong password yields a wrong KEK, and unwrapping then fails its integrity check.

`vault.cryptomator` is a **JWT** (JSON Web Token, RFC 7519), a compact signed claims format (Jones et al., abstract, sec. 1). The vault's JWT is signed with HS256 (HMAC-SHA-256) using the 512-bit master key, and it names the format (8) and the cipher combination (Cryptomator, "Security Architecture"). The `versionMac` field is HMAC-SHA-256 of the vault version number, to prevent an undetected downgrade (Cryptomator, "Security Architecture"). **UUID**s (RFC 9562) identify the vault and each directory (Davis et al.; Cryptomator, "Vault Cryptography").

**Why.** These are the building blocks the chosen format prescribes, so using them keeps the vault readable by independent Cryptomator software, which is the project's long-term recovery requirement ([RECOVERY.md](RECOVERY.md), [CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)).

### 4.6 PBKDF2 and the PBKDF family

**PBKDF** means password-based key derivation function. PBKDF2, first defined in PKCS #5 v2.0 as RFC 2898 (Kaliski) and republished as RFC 8018 (which obsoletes RFC 2898), applies a pseudorandom function repeatedly; the iteration count increases the cost of brute-force and dictionary attacks by log2(c) bits of work, and NIST recommends the count be "as large as possible" within usability limits (Moriarty et al., sec. 4.2; NIST, *SP 800-132*). PBKDF2 is compute-hard but not memory-hard, so GPUs and custom hardware run it efficiently. OWASP therefore ranks Argon2id first, scrypt second, and PBKDF2 for cases where FIPS-140 validated algorithms are required (OWASP, "Password Storage"). The app does not use PBKDF2 for a user password. It appears inside scrypt, which starts and ends with one PBKDF2-HMAC-SHA-256 pass (Percival and Josefsson, sec. 6).

### 4.7 Salt and pepper

A **salt** is a random, non-secret value mixed into the KDF so the same password gives different keys in different vaults and precomputed tables do not work (OWASP, "Password Storage"). The scrypt salt is stored in the masterkey file. NIST requires at least 32 bits for verifiers (NIST, *SP 800-63B-4*, sec. 3.1.1.2); the vault uses 8 bytes (64 bits) as the Cryptomator format defines.

A **pepper** is a secret value that is stored separately from the hashes, for example in a hardware module (OWASP, "Password Storage"). The code carries an optional `pepper` argument but the app never sets it. A pepper stored on the stick protects nothing against someone who holds the stick, and one stored elsewhere would break independent recovery with standard Cryptomator software ([CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)).

### 4.8 Randomness

Keys, salts and nonces come from cryptographically secure random generators (**CSPRNG**), which Cryptomator's documentation requires for all key material (Cryptomator, "Security Architecture"). The underlying requirement is that secrets must be unpredictable to an adversary, not merely statistically random (Eastlake et al., sec. 2). The app uses `RandomNumberGenerator` from the .NET library.

## 5. Protective measures that are not encryption

### 5.1 Hostile input

The KDBX importer runs its KDF before the file is authenticated, so an attacker chooses the parameters. The code caps Argon2 memory at 2 GiB, passes at 64 and lanes at 64 before any work starts (`KdbxKeyDerivation.cs`), which follows the RFC 7914 warning about unreasonable parameters (Percival and Josefsson, sec. 14). The vault unlock path is different: `VaultMasterkeyFile.Unlock` rejects only a scrypt cost below 2 or a block size below 1, and sets no upper bound on the values read from `masterkey.cryptomator`. Someone who can edit that file on the stick can therefore make an unlock demand excessive memory or time, a denial of service against the owner only, since the file cannot reveal the key. The project has not capped it, because a cap could refuse a valid vault made by other Cryptomator software; the owner may choose to add one. **DoS** (denial of service) means making software unavailable by exhausting resources. **XXE** (XML External Entity) attacks abuse XML entity resolution; OWASP's first rule is to disable DTDs whenever possible (OWASP, "XML External Entity Prevention"). **DTD** is a Document Type Definition. The app's XML readers prohibit or ignore DTDs and use no resolver ([SECURITY-REVIEW.md](SECURITY-REVIEW.md), round 7). A **zip bomb** or **decompression bomb** is a small file that expands to an enormous size; the extractors cap decompressed bytes ([SECURITY-REVIEW.md](SECURITY-REVIEW.md), round 7).

### 5.2 Side channels and timing

A **side channel** is information leaked by how a computation runs (time, memory access pattern, power) rather than by its output. Argon2id's data-independent first phase addresses memory-access side channels (Biryukov et al., sec. 1). For local desktop software the KeePass author considers timing side channels "basically irrelevant" for the KDF choice ("KDBX 4"), which is why this paper does not rely on them. The app still compares MACs and signatures with `CryptographicOperations.FixedTimeEquals`, which takes time that depends on the length of the inputs but not their contents ("CryptographicOperations.FixedTimeEquals Method"). **Zeroisation** means overwriting key buffers after use (`CryptographicOperations.ZeroMemory`); it cannot reach .NET strings ([SECURITY-REVIEW.md](SECURITY-REVIEW.md)).

### 5.3 Download trust: checksums, attestation, SmartScreen, MotW

Each release publishes `SHA256SUMS.txt`, a file of SHA-256 digests a user can compare against (NIST, *FIPS 180-4*). Each package also carries a **build-provenance attestation**: a cryptographically signed claim, created with Sigstore, that links the artifact to the workflow, repository and commit that built it. GitHub says attestations are not a guarantee that an artifact is secure, and they provide SLSA v1.0 Build Level 2 by themselves ("Artifact Attestations"). Users verify with `gh attestation verify`, as described in the comments of `.github/workflows/release.yml`. **Provenance** is the recorded origin of an artifact; **attestation** is the signed statement of it. **SLSA** is a supply-chain security framework with levels.

**SmartScreen** is a Windows reputation check for downloaded apps. If a file or its certificate has no established reputation, SmartScreen warns the user ("Microsoft Defender SmartScreen"). The Windows builds are unsigned and new, so users see that warning ([SECURITY-REVIEW.md](SECURITY-REVIEW.md)). **Mark of the Web (MotW)** is a marker that Windows adds to files from the internet or the Restricted zone; it is recorded as a `ZoneId` value (viewable as `file:Zone.Identifier`), and it applies only to files on NTFS volumes, not FAT32 ("Macros from the Internet Are Blocked by Default in Office"). The source used here describes MotW in the context of Office macro blocking. This paper does not claim that MotW is what triggers the SmartScreen prompt for the app.

### 5.4 SBOM, secret scanning, PII scanning

A **Software Bill of Materials (SBOM)** is a formal record of the components used to build software and their relationships (National Telecommunications and Information Administration, *The Minimum Elements*). **CycloneDX** is an SBOM specification whose JSON file is conventionally named `bom.json` (CycloneDX, "Specification Overview"); the project commits one at `sbom/bom.json` ([SBOM.md](../sbom/SBOM.md)).

**PII** (personally identifiable information) is information that can identify a person; NIST SP 800-122 gives guidance on identifying and protecting it (NIST, *SP 800-122*). The repository is public, so the PII scanner `tools/pii_scan.py` runs in git hooks ([PII-SCANNING.md](PII-SCANNING.md)). One of its detectors checks payment-card numbers with the **Luhn** check, a check-digit scheme invented to catch transcription errors such as swapped digits (Luhn, "Computer for Verifying Numbers"). Luhn is error detection, not security, and its role in the scanner is only to separate likely card numbers from random digit strings. The **secret scanner** `scripts/scan-secrets.ps1` looks for private keys, hard-coded credentials and cloud tokens ([HARDENING.md](HARDENING.md)).

## 6. Quantum computing and AI: future-reference backlog

**FUTURE-REFERENCE BACKLOG item FRB-1 (tracked in [BACKLOG.md](../BACKLOG.md)).** The app uses classical primitives only and is not post-quantum. That is appropriate for a personal offline vault whose realistic attacker is a thief holding a stolen stick and guessing a weak password. Shor's algorithm breaks integer factoring and discrete logarithms on a quantum computer (Shor, abstract), so it defeats RSA (Rivest-Shamir-Adleman) and Diffie-Hellman, and a 2026 preprint applies it to the elliptic-curve discrete logarithm (Häner et al., abstract). The app's data at rest uses none of them. A search of `src/` and `tools/` finds no public-key code, and the vault and export keys come from a password and symmetric primitives, so Shor has nothing to attack. Grover's algorithm speeds up brute-force key search quadratically. In the worst case that halves the effective length of a symmetric key, so AES-256 keeps roughly 128 bits of security, a figure derived from NIST's statement that a key "up to twice as long" answers Grover (NIST, "Post-Quantum Cryptography FAQs"). NIST also judges that Grover's advantage is likely small in practice, because its steps must run in series while real attacks run in parallel, and that AES-192 and AES-256 "will still be safe for a very long time" (NIST, "Post-Quantum Cryptography FAQs"). Published resource estimates give the circuit and qubit costs of Grover against each AES key size (Grassl et al., abstract). This paper makes no specific claim about Grover's effect on HMAC-SHA-256 or the memory-hard KDFs, because it has no source that quantifies it. For AI, machine-learning guessers such as PassGAN (a password generative adversarial network, GAN) learn the distribution of real leaked passwords. In their authors' tests they added 51% to 73% more matches when combined with Hashcat, a conventional guessing tool (Hitaj et al., abstract). That sharpens attacks on human-chosen passwords, the weak point this paper already names. It gives no advantage against a random passphrase or an AES key, and this paper cites no published attack that uses AI to recover AES or scrypt-derived keys. A migration would apply only where public-key cryptography enters. NIST has standardised ML-KEM for key establishment (NIST, *FIPS 203*) and ML-DSA for signatures (NIST, *FIPS 204*). A September 2026 preprint, not peer reviewed, estimates that the 256-bit secp256k1 elliptic-curve discrete logarithm could be solved in about 26 days on a trapped-ion machine with roughly 20,000 physical qubits (Häner et al., abstract). The places to watch are therefore build attestation and provenance, which rely on signed claims (the signature algorithm is not named in the cited GitHub page), any future sharing or recovery feature built on public keys, and the Cryptomator format itself, not today's symmetric vault. The review triggers are listed in the BACKLOG entry. Until one occurs, keep the passphrase long and random, keep the cost parameters as they are, and re-read this paragraph at each release.
## 7. Standards referenced

| Standard | What it is | Why it matters here |
|---|---|---|
| RFC 5297 (AES-SIV) | Deterministic authenticated encryption mode (Harkins) | Encrypts file names and directory IDs |
| RFC 7914 (scrypt) | Memory-hard password KDF (Percival and Josefsson) | Derives the vault KEK, N = 2^20, r = 8, p = 1 |
| RFC 9106 (Argon2) | Memory-hard password hashing, Argon2id primary (Biryukov et al.) | KDF for the KeePass export |
| RFC 3394 (AES Key Wrap) | Wraps key material under a KEK (Schaad and Housley) | Protects the two vault master keys |
| RFC 2104 (HMAC) | Keyed-hash MAC (Krawczyk et al.) | Version MAC, config signature, KDBX authentication |
| RFC 8439 (ChaCha20-Poly1305) | Stream cipher and AEAD, obsoletes RFC 7539 (Nir and Langley) | KDBX inner stream cipher |
| RFC 2898, RFC 8018 (PKCS #5) | PBKDF2 and password-based cryptography; RFC 8018 obsoletes RFC 2898 (Moriarty et al.) | Background for the PBKDF family, context for scrypt |
| RFC 7519 (JWT) | Signed JSON claims | `vault.cryptomator` |
| RFC 9562 (UUID) | 128-bit identifiers | Vault and directory IDs |
| RFC 4086 | Randomness requirements (Eastlake et al.) | Basis for entropy and random-salt guidance |
| FIPS 197 | AES (NIST) | The block cipher everywhere |
| FIPS 180-4 | SHA-2 family, including SHA-256 (NIST) | Checksums, HMAC-SHA-256, SHA-512 in KDBX |
| NIST SP 800-38A, 38B, 38D | CBC/CTR modes, CMAC, GCM | KDBX content cipher, SIV internals, vault content |
| NIST SP 800-132 | Password-based KDF recommendation | Iteration count and salt context |
| NIST SP 800-63B-4 | Password guidance | Length, blocklists, no composition rules |
| NIST SP 800-122 | Protecting PII | Basis for the PII scanning effort |
| FIPS 203, FIPS 204 | ML-KEM and ML-DSA (post-quantum) | Reference point for section 6 only |
| Cryptomator vault format 8 | Vault layout (Cryptomator docs) | The whole vault |
| KeePass KDBX 4 | Password database format | The export and import format |
| CycloneDX, NTIA minimum elements | SBOM format and content | Supply-chain transparency |
| SLSA, Sigstore via GitHub attestations | Build provenance | Release verification |

NIST SP 800-38D, 800-38A, 800-38B, 800-132 and FIPS 180-4 each carry a NIST planning note that a revision is coming. The content the project relies on stays valid until a revision says otherwise.

## 8. Glossary and acronyms

Terms are listed in alphabetical order. "Where" points to the section of this paper or to the file that uses the term.

| Term | Expansion and meaning | Where |
|---|---|---|
| AAD | Additional Authenticated Data (NIST term; also called associated data): unencrypted data covered by an AEAD tag, for example chunk number and header nonce | 4.2 |
| AEAD | Authenticated Encryption with Associated Data: encryption plus tamper detection in one operation | 4.2 |
| AES | Advanced Encryption Standard, FIPS 197 block cipher | 4.2 |
| AES-256-CBC | AES with a 256-bit key in CBC mode: the KDBX export's content cipher | 4.4 |
| AES-CBC | AES in Cipher Block Chaining mode: confidentiality only | 4.4 |
| AES-CTR | AES in counter mode: turns AES into a stream cipher. Used inside AES-SIV | 4.3 |
| AES-GCM | AES in Galois/Counter Mode: AEAD used for file content | 4.2 |
| AES-KDF | KeePass's older key derivation function built on repeated AES rounds (KDBX 3.1). The importer reads it and caps its rounds; the app does not write it | 4.4, 5.1 |
| AES-KW / AES Key Wrap | RFC 3394 key wrapping | 4.5 |
| AES-SIV | AES Synthetic-IV mode, RFC 5297: deterministic AEAD for names | 4.3 |
| AI | Artificial Intelligence. Here, machine-learning password guessers such as PassGAN | 6 |
| Argon2, Argon2d, Argon2i, Argon2id | Memory-hard password functions, RFC 9106. The app uses Argon2id | 4.4 |
| ASIC | Application-Specific Integrated Circuit: custom chips used for fast guessing | 4.1 |
| Attestation | A signed statement, here about how a build was made | 5.3 |
| AWS access key | Cloud credential pattern that the PII and secret scanners look for | 5.4 |
| Brute force | Trying every possible secret | 3 |
| CBC | See AES-CBC | 4.4 |
| ChaCha20 | RFC 8439 stream cipher | 4.4 |
| CI | Continuous Integration: the automatic build and checks on every push | 5.4 |
| CJK | Chinese, Japanese, Korean text, handled by the search index | CRYPTOGRAPHY.md |
| CLI | Command-line interface (`VaultCli`) | HARDENING.md |
| CMAC | Cipher-based MAC (NIST SP 800-38B), the MAC inside S2V | 4.3 |
| Constant-time / fixed-time | Comparison whose duration does not depend on the values compared | 5.2 |
| CSPRNG | Cryptographically Secure Pseudo-Random Number Generator | 4.8 |
| CSV | Comma-Separated Values. The app has no CSV export, so spreadsheet formula injection does not apply ([SECURITY-REVIEW.md](SECURITY-REVIEW.md)) | 5.1 |
| CTR | Counter mode | 4.3 |
| CycloneDX | SBOM specification | 5.4 |
| Dictionary attack | Guessing likely passwords first | 3 |
| DOCTYPE | The XML declaration that introduces a DTD. Rejecting it is the first XXE control | 5.1 |
| DOI | Digital Object Identifier: a persistent link to a publication, used in Works Cited | Works Cited |
| DoS | Denial of Service | 5.1 |
| DTD | Document Type Definition in XML, a source of XXE | 5.1 |
| Entropy | Measure of unpredictability in bits | 3 |
| FIPS | Federal Information Processing Standard, published by NIST | 7 |
| FIPS-140 | FIPS 140, the NIST standard for validating cryptographic modules. OWASP names it as the case where PBKDF2 is still acceptable. This app is not FIPS 140 validated | 4.6 |
| FTS5 | SQLite full-text search engine. Search queries are fully quoted so user text cannot inject query syntax ([SECURITY-REVIEW.md](SECURITY-REVIEW.md)) | 5.1 |
| GB, MB | Gigabyte, megabyte: decimal-style size units used loosely in other docs; this paper uses GiB and MiB | 4.1 |
| GCM | See AES-GCM | 4.2 |
| General computing acronyms | API (application programming interface), CPU (central processing unit), HTML (HyperText Markup Language), OS (operating system), PDF (Portable Document Format), RAM (random-access memory), UI (user interface), USB (Universal Serial Bus), VM (virtual machine), ZIP (archive format) | throughout |
| GMAC | Galois Message Authentication Code, the authentication-only use of GCM (SP 800-38D title) | 4.2 |
| GPL | GNU General Public License. The project avoids GPL dependencies so it can stay MIT licensed | 1 |
| GPU | Graphics Processing Unit, used for fast parallel guessing | 4.1 |
| HMAC | Hash-based Message Authentication Code, RFC 2104 | 4.5 |
| HMAC-SHA-256 | HMAC built on SHA-256; authenticates the vault version, KDBX header and KDBX data blocks | 4.5 |
| HS256 / HS-256 | JWT signature algorithm: HMAC with SHA-256 | 4.5 |
| HTTP | Hypertext Transfer Protocol; an HTTP status code (for example 403) appears in the citation-verification notes | 7 |
| ID | Identifier, for example a directory ID | 4.3 |
| IETF, IRTF, CFRG | Internet Engineering Task Force, Internet Research Task Force, Crypto Forum Research Group: the bodies behind the RFCs cited | 7 |
| IR | Interagency or Internal Report, a NIST publication series (for example NIST IR 8547) | 9 |
| IV | Initialisation Vector | 4.2 |
| JSON | JavaScript Object Notation, a text data format. The vault config and `vault.cryptomator` claims use it | 4.5 |
| JWT | JSON Web Token, RFC 7519 | 4.5 |
| KDBX | KeePass database file format. The app reads 3.1 and 4.x and writes 4 | 4.4 |
| KDBX3, KDBX 4 | KDBX format versions 3.1 and 4. Version 4 adds Argon2, ChaCha20 and HMAC-SHA-256 authentication | 4.4 |
| KDF | Key Derivation Function | 4.1 |
| KEK | Key-Encryption Key: key that wraps other keys | 4.1, 4.5 |
| KiB, MiB, GiB | Binary units: 1,024 bytes, 1,024 KiB, 1,024 MiB | 4.1 |
| Luhn | Check-digit algorithm used by the PII scanner for card numbers | 5.4 |
| MAC | Message Authentication Code | 4.5 |
| Memory-hard | Needs a large amount of memory for each guess | 4.1 |
| MIT | The permissive open-source licence the project and BouncyCastle use | 1 |
| MLA | Modern Language Association, the citation style used in this paper | Works Cited |
| ML-KEM, ML-DSA | NIST post-quantum key-establishment and signature standards | 6 |
| Mode of operation | Method for applying a block cipher to long data | 4.2 |
| MotW | Mark of the Web, a Windows marker on downloaded files | 5.3 |
| .NET | Microsoft's application framework and base class library that the app runs on | 1 |
| NFC | Unicode Normalization Form C, applied to names before encryption | 4.3 |
| NIST | National Institute of Standards and Technology | 7 |
| Nonce | Number used once | 4.2 |
| NTFS, FAT32 | Windows file systems. MotW is recorded only on NTFS | 5.3 |
| NTIA | National Telecommunications and Information Administration, US Department of Commerce, source of the SBOM minimum elements | 5.4 |
| OOM | Out Of Memory. A hostile KDBX file can request more memory than a machine has; the importer reports an error | 5.1 |
| OOXML | Office Open XML documents (`.docx` and similar) that the indexer reads | 5.1 |
| OWASP | Open Worldwide Application Security Project, a non-profit that publishes security guidance cited here | 4.1, 5.1 |
| PBKDF, PBKDF2 | Password-Based Key Derivation Function; PKCS #5 version 2 | 4.6 |
| Pepper | Secret stored apart from the hashes. Not used by the app | 4.7 |
| PII | Personally Identifiable Information | 5.4 |
| PKCS | Public-Key Cryptography Standards series; PKCS #5 is RFC 8018 | 4.6 |
| Post-quantum | Designed to resist quantum attack. This app is not | 1, 6 |
| PR | Pull Request, a proposed change on GitHub | HARDENING.md |
| PRF | Pseudorandom function, a keyed function whose output looks random. S2V and PBKDF2 are built on one | 4.3, 4.6 |
| Provenance | Recorded origin of an artifact | 5.3 |
| RFC | Request for Comments, IETF standards series | 7 |
| RSA | Rivest-Shamir-Adleman public-key cryptosystem, broken by Shor's algorithm on a large quantum computer. Not used by the app | 6 |
| S2V | String-to-vector: the PRF inside SIV | 4.3 |
| Salt | Random non-secret per-vault value | 4.7 |
| SBOM | Software Bill of Materials | 5.4 |
| scrypt | Memory-hard KDF, RFC 7914 | 4.1 |
| SDK | Software Development Kit | HARDENING.md |
| SHA | Secure Hash Algorithm, the family name. See SHA-1, SHA-256, SHA-512 and SHS | 4.5 |
| SHA-1, SHA-256, SHA-512 | Hash functions. SHA-256 for integrity; SHA-1 only for directory paths and long-name shortening; SHA-512 in KDBX key derivation | 4.3, 4.5 |
| SHA256 | Spelling of SHA-256 used in file names such as SHA256SUMS | 5.3 |
| SHA256SUMS | The release file listing SHA-256 digests of each package | 5.3 |
| SHS | Secure Hash Standard, the title of FIPS 180-4 | 7 |
| SIAM | Society for Industrial and Applied Mathematics, publisher of the *SIAM Journal on Computing* in Works Cited | Works Cited |
| Side channel | Leak through timing, memory access or power | 5.2 |
| SIV | Synthetic Initialisation Vector | 4.3 |
| SLSA | Supply-chain Levels for Software Artifacts | 5.3 |
| SmartScreen | Windows reputation check for downloads | 5.3 |
| SP | NIST Special Publication | 7 |
| SSN | Social Security Number, one of the PII patterns scanned | 5.4 |
| TLV | Type-Length-Value: the record layout of KDBX header fields. Length fields in a hostile file are bounds-checked before use | 5.1 |
| Unicode normalization | Converting equivalent character sequences to one form | 4.3 |
| URL | Uniform Resource Locator, a web address | Works Cited |
| US | United States. Appears only in Works Cited (patent and journal details) | Works Cited |
| UTF-8 | The byte encoding of text used for passwords and names before key derivation and encryption | 4.1, 4.3 |
| UUID | Universally Unique Identifier, RFC 9562 | 4.5 |
| UX | User Experience | HARDENING.md |
| VIN | Vehicle Identification Number, one of the PII patterns scanned | 5.4 |
| XML | Extensible Markup Language. KDBX 4 stores entries as XML inside the encrypted container; the app disables DTD processing when reading it | 4.4, 5.1 |
| XXE | XML External Entity injection | 5.1 |
| Zeroisation | Overwriting key material after use | 5.2 |

## 9. Code versus documentation: notes for the owner

Recorded during the grounding pass. The code is treated as authoritative.

1. **Content cipher.** The task brief described "AES-CTR content". The code encrypts file content with **AES-GCM** (`VaultContent.cs`, `VaultConfigFile.CipherCombo = "SIV_GCM"`), which matches CRYPTOGRAPHY.md. AES-CTR appears only inside AES-SIV. The other Cryptomator combination, `SIV_CTRMAC`, is not written by the app. This paper follows the code.
2. **Stale code comment.** The class summary of `Rfc5297Siv.cs` says "a 256-bit key (AEAD_AES_SIV_CMAC_256)". The vault actually passes a 64-byte key (`VaultPrimitives.CombineKeys`), which is the 512-bit variant with a 256-bit AES key in each half. The method comment beside it lists 32, 48 and 64 bytes correctly. This is a comment issue only.
3. **Export cost default.** `Argon2Cost` defaults to 64 MiB and 2 passes (`Kdbx4Writer.cs`). The app's export path overrides it with 1 GiB and 4 passes (`KdbxCredentialMapper.ExportArgon2Cost`), matching THREAT-MODEL.md. A direct caller of `KdbxCodec.Write` without a cost would get the lower default.
4. **KeePass compatibility of Argon2id.** The KeePass KDBX 4 page fetched for this paper says KeePass supports only the Argon2d variant ("KDBX 4"). The app writes Argon2id. That page may be out of date, and this paper did not test whether a given KeePass client opens an Argon2id export. The manual interoperability drill in [HARDENING.md](HARDENING.md) covers Cryptomator only. Consider adding a KeePass and KeePassXC round trip.
5. **RFC 7539 wording.** SECURITY-OVERVIEW.md source 10 says RFC 7539 is "updated by RFC 8439". RFC 8439's own header says it **obsoletes** RFC 7539 (Nir and Langley, abstract). The test vectors are the same family. The wording in that file could be corrected.
6. **Unsourced performance figures.** THREAT-MODEL.md says scrypt at this setting costs "roughly a second per guess on a fast CPU core" and that GPU rigs are limited to "tens of guesses per second". Neither figure has a cited source or a recorded measurement, and this paper does not repeat them.
7. **NIST IR 8547.** The draft "Transition to Post-Quantum Cryptography Standards" is marked "Withdrawn" on the NIST page at the time of checking (1 Jan 2027), so it is not cited here.
8. **Cited NIST pages with revisions pending.** See the note under section 7.

## Works Cited

Entries are alphabetical. Every source was checked on the access date given, by the route recorded in the log. Some DOIs were not fetched as cited: the Shor DOI returns HTTP 403 to scripted requests, so Crossref and arXiv were used instead. [.whitepaper-citations-check.md](.whitepaper-citations-check.md) records the per-source result and the claim each source supports.

"About Bouncy Castle." *Bouncy Castle*, Legion of the Bouncy Castle Inc., www.bouncycastle.org/about/. Accessed 1 Jan. 2027.

"Artifact Attestations." *GitHub Docs*, GitHub, docs.github.com/en/actions/concepts/security/artifact-attestations. Accessed 1 Jan. 2027.

Biryukov, Alex, et al. *Argon2 Memory-Hard Function for Password Hashing and Proof-of-Work Applications*. RFC 9106, Internet Research Task Force, Sept. 2021, www.rfc-editor.org/rfc/rfc9106. Accessed 1 Jan. 2027.

"CryptographicOperations.FixedTimeEquals Method." *Microsoft Learn*, Microsoft, learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.fixedtimeequals?view=net-10.0. Accessed 1 Jan. 2027.

Cryptomator. "Security Architecture." *Cryptomator Documentation*, docs.cryptomator.org/security/architecture/. Accessed 1 Jan. 2027.

Cryptomator. "Vault Cryptography." *Cryptomator Documentation*, docs.cryptomator.org/security/vault/. Accessed 1 Jan. 2027.

CycloneDX. "Specification Overview." *CycloneDX*, OWASP Foundation, cyclonedx.org/specification/overview/. Accessed 1 Jan. 2027.

Davis, Kyzer R., et al. *Universally Unique IDentifiers (UUIDs)*. RFC 9562, Internet Engineering Task Force, 2024, www.rfc-editor.org/rfc/rfc9562. Accessed 1 Jan. 2027.

Eastlake, Donald, 3rd, et al. *Randomness Requirements for Security*. RFC 4086, Internet Engineering Task Force, June 2005, www.rfc-editor.org/rfc/rfc4086. Accessed 1 Jan. 2027.

Grassl, Markus, et al. "Applying Grover's Algorithm to AES: Quantum Resource Estimates." *Post-Quantum Cryptography (PQCrypto 2016)*, Springer, 2016, pp. 29-43, https://doi.org/10.1007/978-3-319-29360-8_3. Preprint: arXiv:1512.04965, arxiv.org/abs/1512.04965. Accessed 1 Jan. 2027.

Häner, Thomas, et al. "Computing 256-bit Elliptic Curve Discrete Logarithms in 26 Days on a Fault-Tolerant Trapped-Ion Quantum Computer with 20,000 Qubits." *arXiv*, 4 Sept. 2026, arxiv.org/abs/2609.05625. Preprint, not peer reviewed. Accessed 1 Jan. 2027.

Harkins, Dan. *Synthetic Initialization Vector (SIV) Authenticated Encryption Using the Advanced Encryption Standard (AES)*. RFC 5297, Internet Engineering Task Force, Oct. 2008, www.rfc-editor.org/rfc/rfc5297. Accessed 1 Jan. 2027.

Hitaj, Briland, et al. "PassGAN: A Deep Learning Approach for Password Guessing." *arXiv*, 2017, arxiv.org/abs/1709.00440, https://doi.org/10.48550/arXiv.1709.00440. Accessed 1 Jan. 2027.

Jones, Michael B., et al. *JSON Web Token (JWT)*. RFC 7519, Internet Engineering Task Force, May 2015, www.rfc-editor.org/rfc/rfc7519. Accessed 1 Jan. 2027.

Kaliski, Burt. *PKCS #5: Password-Based Cryptography Specification Version 2.0*. RFC 2898, Internet Engineering Task Force, Sept. 2000, www.rfc-editor.org/rfc/rfc2898. Obsoleted by RFC 8018. Accessed 1 Jan. 2027.

"KDBX 4." *KeePass Help Center*, KeePass Password Safe, keepass.info/help/kb/kdbx_4.html. Accessed 1 Jan. 2027.

Krawczyk, Hugo, et al. *HMAC: Keyed-Hashing for Message Authentication*. RFC 2104, Internet Engineering Task Force, Feb. 1997, www.rfc-editor.org/rfc/rfc2104. Accessed 1 Jan. 2027.

Luhn, Hans P. "Computer for Verifying Numbers." US Patent 2,950,048, 23 Aug. 1960, patents.google.com/patent/US2950048A/en. Accessed 1 Jan. 2027.

"Macros from the Internet Are Blocked by Default in Office." *Microsoft Learn*, Microsoft, learn.microsoft.com/en-us/microsoft-365-apps/security/internet-macros-blocked. Accessed 1 Jan. 2027.

"Microsoft Defender SmartScreen." *Microsoft Learn*, Microsoft, learn.microsoft.com/en-us/windows/security/operating-system-security/virus-and-threat-protection/microsoft-defender-smartscreen/. Accessed 1 Jan. 2027.

Moriarty, Kathleen, et al. *PKCS #5: Password-Based Cryptography Specification Version 2.1*. RFC 8018, Internet Engineering Task Force, Jan. 2017, www.rfc-editor.org/rfc/rfc8018. Accessed 1 Jan. 2027.

National Institute of Standards and Technology. *Advanced Encryption Standard (AES)*. FIPS 197, updated 9 May 2023, csrc.nist.gov/pubs/fips/197/final. Accessed 1 Jan. 2027.

---. *Digital Identity Guidelines: Authentication and Authenticator Management*. SP 800-63B-4, 2025, pages.nist.gov/800-63-4/sp800-63b.html, https://doi.org/10.6028/NIST.SP.800-63B-4. Accessed 1 Jan. 2027.

---. *Guide to Protecting the Confidentiality of Personally Identifiable Information (PII)*. SP 800-122, Apr. 2010, csrc.nist.gov/pubs/sp/800/122/final. Accessed 1 Jan. 2027.

---. *Module-Lattice-Based Digital Signature Standard*. FIPS 204, 13 Aug. 2024, csrc.nist.gov/pubs/fips/204/final. Accessed 1 Jan. 2027.

---. *Module-Lattice-Based Key-Encapsulation Mechanism Standard*. FIPS 203, 13 Aug. 2024, csrc.nist.gov/pubs/fips/203/final. Accessed 1 Jan. 2027.

---. "Post-Quantum Cryptography FAQs." *NIST Computer Security Resource Center*, csrc.nist.gov/projects/post-quantum-cryptography/faqs. Accessed 1 Jan. 2027.

---. *Recommendation for Block Cipher Modes of Operation: Methods and Techniques*. SP 800-38A, Dec. 2001, csrc.nist.gov/pubs/sp/800/38/a/final. Accessed 1 Jan. 2027.

---. *Recommendation for Block Cipher Modes of Operation: The CMAC Mode for Authentication*. SP 800-38B, updated 6 Oct. 2016, csrc.nist.gov/pubs/sp/800/38/b/upd1/final. Accessed 1 Jan. 2027.

---. *Recommendation for Block Cipher Modes of Operation: Galois/Counter Mode (GCM) and GMAC*. SP 800-38D, Nov. 2007, csrc.nist.gov/pubs/sp/800/38/d/final. Accessed 1 Jan. 2027.

---. *Recommendation for Password-Based Key Derivation*. SP 800-132, Dec. 2010, csrc.nist.gov/pubs/sp/800/132/final. Accessed 1 Jan. 2027.

---. *Secure Hash Standard (SHS)*. FIPS 180-4, Aug. 2015, csrc.nist.gov/pubs/fips/180-4/upd1/final. Accessed 1 Jan. 2027.

National Telecommunications and Information Administration. *The Minimum Elements for a Software Bill of Materials (SBOM)*. US Department of Commerce, 12 July 2021, www.ntia.gov/report/2021/minimum-elements-software-bill-materials-sbom. Accessed 1 Jan. 2027.

Nir, Yoav, and Adam Langley. *ChaCha20 and Poly1305 for IETF Protocols*. RFC 8439, Internet Research Task Force, June 2018, www.rfc-editor.org/rfc/rfc8439. Accessed 1 Jan. 2027.

OWASP Foundation. "Password Storage Cheat Sheet." *OWASP Cheat Sheet Series*, cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html. Accessed 1 Jan. 2027.

OWASP Foundation. "XML External Entity Prevention Cheat Sheet." *OWASP Cheat Sheet Series*, cheatsheetseries.owasp.org/cheatsheets/XML_External_Entity_Prevention_Cheat_Sheet.html. Accessed 1 Jan. 2027.

Percival, Colin, and Simon Josefsson. *The scrypt Password-Based Key Derivation Function*. RFC 7914, Internet Engineering Task Force, Aug. 2016, www.rfc-editor.org/rfc/rfc7914. Accessed 1 Jan. 2027.

Rogaway, Phillip, and Thomas Shrimpton. "Deterministic Authenticated-Encryption: A Provable-Security Treatment of the Key-Wrap Problem." *Cryptology ePrint Archive*, Paper 2006/221, eprint.iacr.org/2006/221. Accessed 1 Jan. 2027.

Schaad, Jim, and Russell Housley. *Advanced Encryption Standard (AES) Key Wrap Algorithm*. RFC 3394, Internet Engineering Task Force, Sept. 2002, www.rfc-editor.org/rfc/rfc3394. Accessed 1 Jan. 2027.

Shor, Peter W. "Polynomial-Time Algorithms for Prime Factorization and Discrete Logarithms on a Quantum Computer." *SIAM Journal on Computing*, vol. 26, no. 5, 1997, pp. 1484-1509, https://doi.org/10.1137/S0097539795293172. Preprint: arXiv:quant-ph/9508027, arxiv.org/abs/quant-ph/9508027. Accessed 1 Jan. 2027.

Unicode Consortium. "Unicode Normalization Forms." *Unicode Standard Annex #15*, www.unicode.org/reports/tr15/. Accessed 1 Jan. 2027.
