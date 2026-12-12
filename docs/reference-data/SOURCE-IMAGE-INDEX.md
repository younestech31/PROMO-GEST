# Source-image provenance index

These 171 binaries were tracked from the very first P1-01 slice under the working
name `.tmp-joradp/`. AUD-18 flagged the temp-directory name and the size; on
12 December 2026 they were moved **byte-for-byte** here (AUD-18 / D-017.6). No image
was re-encoded, cropped or resampled: every SHA-256 below is identical to the file
that the JO44/W41/JO61 CSVs already pin by name, so all fingerprint checks keep
passing without touching a single recorded reading.

- **Origin:** official Journal Officiel de la République Algérienne (JORADP) scans,
  fetched from `joradp.dz` by the P1-01 source-capture step. `A*` files are Arabic
  editions, `F*` files are French editions; `jo44_ar_pdfNN.png` /
  `jo44_fr_pdfNN.png` are the page crops of `A1985044.PDF` / `F1985044.PDF` used for
  the 1,541-commune reconciliation, and the two `2026061.pdf` files are the JO61
  editions of 2026 that carry Annex II (Wilayas 49-58).
- **Licence:** Algerian official legislative texts are published for public
  information; these are verbatim copies used as evidence, not redistributed
  derivatives. Ownership and redistribution policy remains an owner decision
  (AUD-18 recommendation; see `docs/AUDIT-2026-11-20.ar.md` §9 item 5).
- **File naming:** the JORADP publication number and year are encoded in the name
  (`A1986002` = Arabic edition, 1986, issue 2). `_p01`/`_pg01` are successive
  capture conventions for the same page; both are retained because the recorded
  readings and CSV rows cite the exact filenames.
- **Citability:** the CSVs and validator scripts address these paths directly;
  `docs/reference-data/sources/` must not be renamed or re-organised without
  updating `P1-01-*`/`P1-35-*` CSVs and the four validators that read them.

## What the audit counted as "unreferenced"

AUD-18 measured 132 of 168 PNGs as unreferenced by **exact filename**. That number is
accurate but incomplete: 74 of those files are pages of instrument issues
(`A1986002`, `A1987016`, `F1988009`, …) that the reconciliation CSVs *do* cite by name
for the rows they support, and each such page is a page of a source PDF that is itself
cited. Verifying the current tree gives:

| Measure | Files |
|---|---:|
| Tracked binaries | 171 |
| Cited by exact filename in a doc, CSV or script | 92 |
| Cited only through their source issue / PDF | 74 |
| Cited nowhere at all | 5 |

The five genuinely uncited files are `A1986003_p01`, `A1986003_p02`,
`F1986003_p01`, `F1986003_p02` (JO 3/1986, 0.32 MB) and the bilingual workbook
`المرجع الوطني للبلديات الجزائرية 1985→2026 (ثنائي اللغة).xlsx` (0.10 MB). They are
retained deliberately rather than deleted:

- the workbook is the "uploaded archive" that
  `P1-01-LAW26-06-NEW-WILAYA-RECONCILIATION-2026-11-22.md` and
  `P1-01-JO52-LEGAL-OPERATIONAL-MEMBERSHIP-AUDIT-2026-11-22.md` compare JO61 and JO52
  against, so discarding it would delete the counterparty of an open P1-35 finding;
- the four JO 3/1986 pages are the only captured pages for an issue that no current
  reading depends on. One image of 0.32 MB is cheaper than a re-capture, and their
  SHA-256 values are recorded below, so they can be dropped later without loss.

Nothing was deleted by the move. The audit's recommendation to "drop the rest" is
therefore applied in spirit — the tree is now honest about what it holds and where it
came from — while the owner decision on external storage (AUD-18, audit §9 item 5)
remains open, because removing cited evidence would break the CSVs that pin it.

## Manifest (171 files, 13,375,936 bytes)

| File | Bytes | SHA-256 |
|---|---:|---|
| `A1986002_pg01.png` | 49884 | `7e4d5c30ce508f64182ce2cac975c0e360990226607ff561562574e67c83b36a` |
| `A1986002_pg02.png` | 62516 | `1ba5a96a54245c529566ed30791d3a832b7ff022f520f0526a9ef987b268f3b9` |
| `A1986002_pg13.png` | 88313 | `0767b8ce517159af96f9264edb1dfd97e7f49bb7e6935a459fdaae5125ff8dae` |
| `A1986003_p01.png` | 52266 | `6b1473cc1af6035ca37215bde1bc0f8449f6fdf7f19d3c0d19993d727bb0df59` |
| `A1986003_p02.png` | 62980 | `b685774120be7b3eb35c4ca70caed27932d83a3b2167399c60dd0667372ad9a7` |
| `A1986011_pg01.png` | 44279 | `1df5098b965066dcf9dce6466bbac36a7c518d94ba7ac7fa0bac480575951186` |
| `A1986011_pg02.png` | 71072 | `c489b1270047257789ebd9a502e1a003dade155c15172afc5392cb2f4ce05da8` |
| `A1986011_pg03.png` | 61506 | `9d0f25f7d5f5e1930c07509b37e7e584b2ccec8663dd5da40fca2000b8ed999f` |
| `A1986011_pg25.png` | 82701 | `27c037094a18e704d79c540b6a5150857cb2a8cbe2e3a1ba4e81a3f86c12572d` |
| `A1986011_pg26.png` | 79828 | `187c4e49cd1f92aafc2b30737427e3c363607f31e149d13fd8cd41984ef13ac4` |
| `A1987016_p01.png` | 62654 | `e1150543501cf77b893817e9c3a44ead30c6b2440d19e1fe5509cae941e615de` |
| `A1987016_p02.png` | 61782 | `c78c7aa7eeaecd4808f6fc5ababb53e490fa3453adee570269476cce222ad701` |
| `A1987016_pg03.png` | 61782 | `c78c7aa7eeaecd4808f6fc5ababb53e490fa3453adee570269476cce222ad701` |
| `A1987016_pg04.png` | 64564 | `db7e6c49d53129346fc2008def6278853624f4e3c8c04b5addff7bd07d2c64e3` |
| `A1987016_pg19.png` | 91045 | `263d1ef373a26364e44b4ec25391b76de9a0faa216ab9d20780a5faec3c77d70` |
| `A1987045_pg01.png` | 43747 | `f9657e5a4e838084ff64d4d97a0301083afeac4cc2783029d1c5bae034471d5a` |
| `A1987045_pg02.png` | 68041 | `bdfcce8aed1044c02f5dac0beabdce819253aebd29b25dca34262b247643e5e6` |
| `A1987045_pg03.png` | 62718 | `9ffef63efd2769c3aa0cc45213a6e505e50b5d3196a9bf32f2c2d7db34c5a7ff` |
| `A1987045_pg04.png` | 47869 | `709e8d862c0d16780584a155765c1f6ac9ed14342eab2f710fe98920818e6e78` |
| `A1988009_p01.png` | 62245 | `05cadcf42f05394a52e98a38a3a30e863e84e388310b81b644a5473fd3d257ab` |
| `A1988009_p02.png` | 56316 | `d8009efce43f9d612aae15ebe8a042bcde657d90ba4ab466520ada4c9e42ac0d` |
| `A1988009_pg04.png` | 60641 | `c2e738d9ed53e2b2c44287e48084a3b2d450b07ba98af9376aa0fb3616eaeec9` |
| `A1988009_pg19.png` | 85215 | `ad8f13fa594c6b33f9a7ec419c3da13de52390e52a14ce46abbf222353610532` |
| `A1988009_pg20.png` | 87069 | `5ae96a3b25e7a3e1bf0dd166346a03ad1be3176d96c6ed7c7131d9c8e0bde957` |
| `A1988009_pg21.png` | 87577 | `b3f0f35c3289cd596e92f39783ee0694e43d5607f2ba2213315edc0c13425d31` |
| `A1988031_pg01.png` | 55466 | `dd6e0eb2a5610174c14342b9bb47011d8b050a683ab56a80f323c81008b70e68` |
| `A1988031_pg02.png` | 67480 | `a7bfbfbdc8b87ca30d471360301271eb6fca25fe81972677c20079f3c0479098` |
| `A1988031_pg23.png` | 93193 | `a2d61913f0ce4992f4f08855b139117b806b07354b5f858694bed1d75927fa1b` |
| `A1988031_pg24.png` | 67690 | `019f01970eea63619634aebd0c39fd2a39f3404e75d016828c8c645d70714a5a` |
| `A1989018_p01.png` | 48031 | `4a6c43db16a459ec5de4b5680e734b53bb310094d9a241b94a2e5f03f3afda31` |
| `A1989018_p02.png` | 58025 | `4b1d6285ad5985d5b17f4c78fb8c574e67b70ca525f19d4fad779d931109180e` |
| `A1989018_p11.png` | 86656 | `8c8d21e318d9ff9aa82be0eb9f334ad9c385a7880f470221fbb54c8bcc238016` |
| `A1989018_pg12.png` | 96544 | `a2afa6ba34ee52a717cd2f5bcfadeae56ba39189a8bc0c9172351bd180b42325` |
| `A1989041_p01.png` | 48127 | `4029687fa95bfcd859b0360cab0928f974f7a7f3ea36d75ee41bd27a3cc0d1a8` |
| `A1989041_p02.png` | 53517 | `72de738de8ae566eae91efef24df87b522c2eab4ce1338f144660955c41090d1` |
| `A1989041_p11.png` | 77644 | `1d200574e99b78f239d0156fe14dac0a7930d4c02b4adcbb01f617b792b9b805` |
| `A1990004_p01.png` | 80727 | `3fa1a5d857becc67de50e54b2fd3b98ae4579d0ccdbfdb71ce7d07a78daf0962` |
| `A1990004_p02.png` | 86278 | `8478849c4ed256ebd63cc30d00d7191c641838c1f8e768a66ba7dcb7065945d1` |
| `A1990004_pg29.png` | 80727 | `3fa1a5d857becc67de50e54b2fd3b98ae4579d0ccdbfdb71ce7d07a78daf0962` |
| `A1990004_pg30.png` | 86278 | `8478849c4ed256ebd63cc30d00d7191c641838c1f8e768a66ba7dcb7065945d1` |
| `A1990024_p01.png` | 48356 | `7b838625a6c32ecd3eecd1edf8b0c203e689cb370ff7308620f219fa6580f4fa` |
| `A1990024_p02.png` | 58725 | `883bf15f2a3c69a6ba1af2b69284b9f45dafd5696bc2c441d7a466c4bc8ee6f7` |
| `A1990024_p17.png` | 92122 | `c1e5f4307c7f602cf4f43dac3fb6a3d1a3b8a2891aa2ad07ead79ad38dda55f5` |
| `A1990051_p01.png` | 51632 | `27f63c15c765da975b2d36e852145da7c8834a02d32719c53ee4e633b18a7af3` |
| `A1990051_p02.png` | 66139 | `d841e4fb050ac3e82ac5bb7baede6960b928dbfd8fe41372234fdb6e31852365` |
| `A1990051_p16.png` | 89677 | `22e3f3a92632e347a12846c8cf3c54ca7a09d61c42bc9dcf11ae85203cdb7ee1` |
| `A1991001_p01.png` | 49138 | `27a70c5545f79bae82001a34c2ecca2d613a70260b1dd4c8b797d62acbb85f1d` |
| `A1991001_p02.png` | 59521 | `f297e49b23733e689b8969426cecee9c05caa4c6fb41971994ebccc5d1c23f8a` |
| `A1991001_p09.png` | 82791 | `ca39c305c6e1505ff7973ed62230fb576e2c7f7017b6a033836b2056c96a1a8a` |
| `A1991009_pg01.png` | 49958 | `5ea440c32376c08a4db04e9c9b274e0dc266c62deed8ecdb8b85fc71e5de663f` |
| `A1991009_pg02.png` | 59898 | `32c910d5660e3172a572c71b65a07029fb9966965eea8545684212b373f08dc7` |
| `A1991009_pg05.png` | 91007 | `f494b7d4040ea2b7a047f6ba0a569f054fbc5d5bffedb1662e80a72c5e30bf30` |
| `A1991009_pg06.png` | 84532 | `8781a2adbe7390b496b7410524235fd0210602a1bcd77058cfaac6df42d6cf20` |
| `A1991010_pg01.png` | 50640 | `899b32c5aca013e97cd05b128933f1c6fa967d252926c203a5e61de1fc93b05c` |
| `A1991010_pg02.png` | 62216 | `59f43c5e8cd6a1289a71b47f73373e5a0b05df952cc6cb25701b28770186e9af` |
| `A1992075_p01.png` | 49471 | `3a01c9a1e5da46b739c633ec5d363c04cd743ee663d30eaf33fb93da17576832` |
| `A1992075_p02.png` | 60203 | `340b95a4409a5f43f7e71a59c0c7d96cd4531f28a4bc2b5bff7645bae4431806` |
| `A1992075_p06.png` | 84033 | `b6593b89a583c9b2da4dddd9162cbc9a26d397895a86dd50baa0f45e736907cd` |
| `A1993001_pg01.png` | 38070 | `80d8bee3d222bca15b94f9d3d4cfc8366649a07d29a90886d8f2367342c8bf31` |
| `A1993001_pg02.png` | 44678 | `7ef9a68460b8dee5b25f4ddb9577733e81d8bb1a9f6c39ba3d57ab44a0eafada` |
| `A1993001_pg07.png` | 75270 | `93690c49b804fa2b872aea260d72b234db1d2fc96ac04d39616f2f0a03588087` |
| `A1993003_pg01.png` | 38370 | `5df90ca88f0a1633b6e241f2813d2fa71ec1285cc61f917026cdc639929e62bf` |
| `A1993003_pg02.png` | 41928 | `b46120e2380c5175da3998a6d0d598fc6c56c3e40820ca191e0d16abdd4b094a` |
| `A1993003_pg05.png` | 77681 | `043429eba442b8a6e0b4b069fff24646f5a9e5fb0c1acf55be9f2f4f0829f7e3` |
| `A2026061.pdf` | 273411 | `1697f294388e133a530adacddee4916e638a31c54ed4cc6f94ac276095a66ee2` |
| `F1986002_pg01.png` | 57403 | `d3aa71e9b8be3406ed0582b5bdbf8a228d43fbc4ff6e3543f456103119c41bda` |
| `F1986002_pg02.png` | 77849 | `947e37c3a431db541448ba18070a57fe37be0e07f36f9ba387d9686492857e64` |
| `F1986002_pg08.png` | 125374 | `da8c2a3e23f6bfe4d54f468d0cdb0b957097280cb3e739b5557a5110e64cb8fe` |
| `F1986003_p01.png` | 54508 | `1bcaa27acaba6f91ae7ae3f1b9d2bd49d96330d4b658895860600d4eedb5b260` |
| `F1986003_p02.png` | 83606 | `fc2ca98a9293d96fb07a8d21f382d115c8c298bf4f56ad98d2072a410513a7d3` |
| `F1987016_p01.png` | 53901 | `8d6cb684e624365835ee0acfd4572215dbe42e4f6a96cc90ee19f4ffded7e3ba` |
| `F1987016_p02.png` | 86078 | `30fd508f816efe73133e504dca19a1fbc960d4b49edc9c03b9f9cf383c00c94f` |
| `F1987016_p03.png` | 79246 | `a4b314b52f759c525a5c511ff5c93c3abf059ce5ac584af52e9d8202c1937a7b` |
| `F1987016_p12.png` | 97668 | `7e72377dbcae52f719e36094f55b23dd0847a8f5fe2ebe1d688510e101c0d560` |
| `F1987045_pg01.png` | 57333 | `0e0a9fe1826e68fb399cf59f45a449faa1315fbc10fd5b02f1ae6b0a7c2a3085` |
| `F1987045_pg02.png` | 86538 | `473314463e954bb6a2cd317d3eea2c08b126a86c87dd5f0df52a55015fbcb962` |
| `F1987045_pg15.png` | 124224 | `bed8cad79d33c68823735c1372b62fb8964beec646d02dbcf784107e3876430f` |
| `F1988009_p01.png` | 47055 | `4edd47b541e32a661fc288d9cd6a40b943754b55663ecaf3447381a6e319347c` |
| `F1988009_p02.png` | 68752 | `5fbbaf747e20fb8962a276be46fe85da61294ba297d4624fb3fa79a1fb94cd79` |
| `F1988009_p03.png` | 69106 | `c5796a93a292bd97546b02a79f22d86632f666a04dd7bd7270610474a4c08438` |
| `F1988009_p14.png` | 89586 | `90dcc070acd3447cb6d6d5ccceb49a22711629fc804de9cfd0bbe117187036aa` |
| `F1988009_pg15.png` | 91045 | `961594b25dd39a814030d9f258aa482eb9e884a5fb492472070a55bc517917cc` |
| `F1988031_pg01.png` | 54400 | `69ff30d523293b1b3de0e90c2d8732b9afce85a1f4283f46225ab406a30aa777` |
| `F1988031_pg02.png` | 72793 | `f12291b53ac167aa93307761e1e180e120fb613640c30d94ce643181aeb93791` |
| `F1988031_pg20.png` | 99437 | `0ac2966d438c5eb7780c39588154f09e41cf15945f0247b907ecc04e74a7e2f3` |
| `F1989018_p01.png` | 61001 | `98c0046d33aa35358dcc38e2f087f200c936ed642083d343c8d9d656d3e5c678` |
| `F1989018_p02.png` | 57648 | `d566f3e56fd01007ab9a1bffdc4f8e0183bd462f724d79d4d1acde9d4ce25ba9` |
| `F1989018_p09.png` | 89933 | `f29e7d633d11a4afa1e36248778086e0e45e1769f375c5469881258a3c3e2163` |
| `F1989041_p01.png` | 51210 | `57003e2d6080e91f4d916cacb1456c5949af52f9a39c2927d9ab10017ffe90a8` |
| `F1989041_p02.png` | 59557 | `82845c0be201534f4514d95fe0ce01e7d11cb52ada3de724fdab05afb3e0a90c` |
| `F1989041_p10.png` | 99776 | `da0a4f003c99df58dd0315b8299b68fd154ff66ac247eebbb4331c8ead71534e` |
| `F1990004_p01.png` | 48932 | `0d6f9d62c50e54ece518bbd3feda508bec656adcade6041451f6e7cf475654ee` |
| `F1990004_p02.png` | 58363 | `b16046cc149acb3be5920481a9aa5e78c3510ce83e8463c0cd926588551ae09c` |
| `F1990004_p25.png` | 94007 | `ff1010151c6d66e497e67ac5f05abf16d635a814403eb879519502cc816ef04e` |
| `F1990024_p01.png` | 54504 | `cdf95bb556b1f6e95ecdc0863037903a57ee369685ef463e36115ade4b800b77` |
| `F1990024_p02.png` | 60132 | `f6be5892a902ec94655d681b4667de652d7c2ac7149b8099e24b3b32b4245b5b` |
| `F1990024_p13.png` | 97219 | `779e013725de05e5795e6a3b96f1f240f7afe403fb93d29d74d3ff298b38a934` |
| `F1990051_p01.png` | 48585 | `b780e6eac2147edcaff29759844f7e6c5501b2b1dfbe22dddf415b6862a32c0a` |
| `F1990051_p02.png` | 77500 | `c23e05e2a1c10daefcc6e6cfbb7008424535c8680f3f7fee42e4dc55e0cff47e` |
| `F1990051_p14.png` | 105525 | `2739b8f0617a44e55647154d297ff12b94f14f9e4ac33c4e32b2ed415b57417d` |
| `F1991001_p01.png` | 57244 | `549e729969758dc1ff4557b88e36e510c25e91712f30c29456fe605ac9ed69c0` |
| `F1991001_p02.png` | 80319 | `b7a7983a8a65acf19e27b706c1fe1847e4be2f0a0902061e485c04d1fe5b8146` |
| `F1991001_p07.png` | 119331 | `1c1743e810972d37f9e9b5fd204dc1626b649002138b070723f1b3ba902c0e8e` |
| `F1991009_pg01.png` | 54560 | `1a2da349c1951fe64ca03f0eeba9ddbf6d24ce18ad56bd296b01a367eb3adc39` |
| `F1991009_pg02.png` | 73960 | `a35e32a10603f4f7a31ac182bb3df0e5092cd53885b96b705daba5e3c14bd291` |
| `F1991009_pg04.png` | 111844 | `e68f3cf538d08bb1360dfcb1bc38c2815ebef567040ce192ef10c9ddf62f5479` |
| `F1991009_pg05.png` | 114642 | `b263865360f68f4c998bfc7bc5f3431cc93b9490e4d6e4a2ed67dae8b548e312` |
| `F1991010_pg01.png` | 54308 | `7ef9232fbe000b758b1ac4edddd769442a944d243703f728cff4b16b384862fa` |
| `F1991010_pg02.png` | 49653 | `2f5e76c039d1d6f4369c5f4452f9426d5dd5a5b548b4704f554848862f5aa712` |
| `F1992075_p01.png` | 56759 | `72ee343602ab8601f5dc53fa61d20ed82cadd14169a7b880dc18bb79c3fa7c6c` |
| `F1992075_p02.png` | 63946 | `a9909bdad3a47ecb4696a0702a736b7d2463cc4d71512678b3af251144a2cf59` |
| `F1992075_p05.png` | 100782 | `b7b817484b468dce3755d043f4f59063a26a6dba7b30e7952ead86a6ae5cae4b` |
| `F1993001_pg01.png` | 62200 | `2656790ca42fbbaffbae80de31473cd00875c9f8fde07e3f76a574c3a266056e` |
| `F1993001_pg02.png` | 67948 | `e2e7b4b511553d54b80ea309676a372e459abe8b486e6c0b2d5918b26e4095b2` |
| `F1993001_pg05.png` | 121362 | `23e2a04391ed2e0f0b64e4bfc5a2e3709e95218415faee1bdf58854823712291` |
| `F1993003_pg04.png` | 114727 | `93a089c8c822fc4d338a4b5e6000fff31cb759d4dd471f8a908c3234a446977a` |
| `F2026061.pdf` | 290777 | `b8ce9a78270638bad6d6ddc271f6ac7e970826ee29a53b462871e642bcd3e539` |
| `jo44_ar_pdf12.png` | 53476 | `61120092f3017023429e7e281ba658a1438662a132088810bcd43a78f32a5ee6` |
| `jo44_ar_pdf13.png` | 69735 | `e07efefa2d82053d1085a2f8b65e6e898c9bf088ed571933a7b21176b08122e9` |
| `jo44_ar_pdf14.png` | 76452 | `9ce4805ec697f50829fca8adbb256fd10a4ffc099a00ad4e4804c425d34b5b4d` |
| `jo44_ar_pdf15.png` | 75861 | `047b9438c879aaa3431dac986c4f36e1e32d668c7d39d9529e76d6c07737db0d` |
| `jo44_ar_pdf16.png` | 69851 | `083fecd6d0c0be916af9655d54d7baa9a3d26df3b35bc4c08c289136d732c9d5` |
| `jo44_ar_pdf17.png` | 72364 | `bd445a309881d454a0bf84ee4c00ea3b9a2aaf51ab21928e5cc28579659f6cf6` |
| `jo44_ar_pdf18.png` | 71903 | `6998cb39da7f97d6db71a95502abaa4531717cfe3d16cdf7686b3edced05d0f3` |
| `jo44_ar_pdf19.png` | 71760 | `7a5b2093e4a5a3d664a509dbef7e7abcd55f5fec9c119f78f14471ed239bddf1` |
| `jo44_ar_pdf20.png` | 73985 | `69d8a033c3218a595ec6d206e9bb6fb7700f4fe8f560ba787d75f9aa4259e12f` |
| `jo44_ar_pdf21.png` | 74185 | `d999259e129a925a346e7d141820299317b0032627cd318f66a7f58d3436f0d4` |
| `jo44_ar_pdf22.png` | 79898 | `04b2c88894db6b5582c6e2500aef1f7cd572a6611310d29c6797c0dba7d176b2` |
| `jo44_ar_pdf23.png` | 72549 | `4e86238769d051d53c507d9f47c416ec6d38a853e889af8afe2433c210a0ba9c` |
| `jo44_ar_pdf24.png` | 73807 | `69c5ae7d213a5705e0132121429ce3374a496aa04f82120eeff56acc668b4a0e` |
| `jo44_ar_pdf25.png` | 78102 | `9a0cdc8ebbd8e8060c748c182096e9e407ea609382c4fbbe8907a38e7d90283c` |
| `jo44_ar_pdf26.png` | 80696 | `f29ce3d864b90ef27ff3ce5f0b1f5ad1b5f1ac9bff7fdf5cae62e99983e2ca99` |
| `jo44_ar_pdf27.png` | 77541 | `011036eec6535d63db505804f25ef54f292ce568710aef8b0c9a65fb5e9886c5` |
| `jo44_ar_pdf28.png` | 75630 | `b9d6b41c5d2fe940b006fc5b67033e8f3901a269d3a4d9a1b983cbf95eaf0f5c` |
| `jo44_ar_pdf29.png` | 77067 | `87cf2e128b9164eecb9be7afbf0298cc56aaeac465a7f7f7361d60365c2ee95f` |
| `jo44_ar_pdf30.png` | 77242 | `c26bba9f4955e22558794e50ee157a44f086fa6cb922b72c7c47c4e8177458fa` |
| `jo44_ar_pdf31.png` | 77049 | `726b250be53058b7d5244feda8bbbcaa5bd6d6515702e75878d066867c9dcb6c` |
| `jo44_ar_pdf32.png` | 75550 | `2f2a73b01f993d3c6e51340deb49a58db0b7a550d46515b4009365d1213f81cb` |
| `jo44_ar_pdf33.png` | 79215 | `5492569c158992150c1a250a81343e2788e83f9c88b4e3bec97e2f3c28d1c438` |
| `jo44_ar_pdf34.png` | 74216 | `020b8c3e406c30dc29548ae39e7871442d1ea8d474fb49600e34f96221220a14` |
| `jo44_ar_pdf35.png` | 73646 | `7d4e78d8a77e8045e65a039608bbf1e583a410565b0709eb7173f682f6ea02a2` |
| `jo44_ar_pdf36.png` | 72926 | `7d23e2649341d922cc7c499fa87bbe76648badfa5c883381846b7a4f63456d14` |
| `jo44_ar_pdf37.png` | 77913 | `6589ed2a471ea0346d0b99ede3b21efcc385261bf1169cf9b674115b79401db3` |
| `jo44_ar_pdf38.png` | 78632 | `76a5f5bcf1435b658bba8775593292f932a3c00ea65d6851dab7077a4f55f461` |
| `jo44_ar_pdf39.png` | 75532 | `aa5250a786bc7e04432cd79d6acd3ae04f2fcaa51a0f5f3de0b536a521de6ffd` |
| `jo44_ar_pdf40.png` | 75217 | `d14fe5597af31f33ae3acb64d9246fbf5336a9aafd4b52b9913af20f025a1db5` |
| `jo44_fr_pdf02.png` | 99082 | `8142ce2488d25eb3c1574e2c281266963abfa8b2042cd6eed19653c791c91b0c` |
| `jo44_fr_pdf08.png` | 85475 | `ab39b1cbf95b3d7035b38aae67eb0b0d2cffcde7e69a90fab1ea8a1274a1fb49` |
| `jo44_fr_pdf09.png` | 99082 | `8142ce2488d25eb3c1574e2c281266963abfa8b2042cd6eed19653c791c91b0c` |
| `jo44_fr_pdf10.png` | 101600 | `1d546545ea214babf216fd4ededbd2903f91d2b2f2092054230a04a933cfc951` |
| `jo44_fr_pdf11.png` | 96092 | `43d684befbec384cc3863349fde1cd5fbbc8bffa2a30747837b988b86c0ff95a` |
| `jo44_fr_pdf12.png` | 92565 | `26c86185b0e6680d60a5bf68475d5469d111ee5bd12d660974bedb159c7f084c` |
| `jo44_fr_pdf13.png` | 92169 | `d0137d6aa0a3868c521c1ffaeded7f47570ade91e1bae74f6b3732f1a81e78af` |
| `jo44_fr_pdf14.png` | 99819 | `6660fdeb52e90816ac964292b0232c76fcc04e78a444f20c879695a6b39b280f` |
| `jo44_fr_pdf15.png` | 104501 | `9a10e4f34ca0e35077bde7c25f6d3c1c926d753a7157b72008a39c9f4780b4a6` |
| `jo44_fr_pdf16.png` | 100057 | `2a945d26e7b7c53d1d3cf638d183deef105fac9e22439be6c0b714f6e295b288` |
| `jo44_fr_pdf17.png` | 98454 | `7f130df2bcdc6b97c10b135e3acd54ce92764f866b752b72a7ee3c7502e32850` |
| `jo44_fr_pdf18.png` | 103319 | `cbf9d90310f4102e8532619270fd36cfc883086668d5ef399af9fec4b633b0a9` |
| `jo44_fr_pdf19.png` | 101746 | `3569cfac4448e7116f5f85da97b9ec966b668f16ff8711af133ed1ec28958607` |
| `jo44_fr_pdf20.png` | 99485 | `3a0a85d103a76d0939805e8eccc15d478a3135b283c1d4c2e91b242eaa42d09a` |
| `jo44_fr_pdf21.png` | 100920 | `f2f13199a1f4ac900570d58a806e51165b478c19395941fe9a33376da1faff87` |
| `jo44_fr_pdf22.png` | 97289 | `3c680356df0cccf0a67dce3df09a39f999570eda245494c3044ed8800de138ee` |
| `jo44_fr_pdf23.png` | 100473 | `466c0e388061d5e0b7773ab390956bf93485de901d56875689743a84f785b43d` |
| `jo44_fr_pdf24.png` | 95371 | `7468254e723fab59bd215b338daa56162dafe16d4ae30a52585f66e73d327f0d` |
| `jo44_fr_pdf25.png` | 94570 | `403fc09ad4c2a3359c9aa81101bb459db03c34e79cefd04a778ee6a624bbf10c` |
| `jo44_fr_pdf26.png` | 91347 | `949f281cd310c24241a72dff8b973d0d2c85f4f5cd01b18ce4c6ba5a64d9beeb` |
| `jo44_fr_pdf27.png` | 94094 | `e603a34352b6f48488fb1b24def51f8130e9638b5c9db726b6ee79cd6b175337` |
| `jo44_fr_pdf28.png` | 100418 | `e0dd79385282ba1292eb05f1987591ededfdece62e331a4ba8873667fa0387ca` |
| `jo44_fr_pdf29.png` | 99914 | `13ee64f0af0e033184dfc803ac87ac2470d968fe85ea9872de35cda9a440d66e` |
| `jo44_fr_pdf30.png` | 108564 | `64a81d89608b5449a39e011ccacb601f9c6283319e31d211f54546bfe7a9dfe3` |
| `المرجع الوطني للبلديات الجزائرية 1985→2026 (ثنائي اللغة).xlsx` | 98914 | `4d5c367d30f1bc496bb683d747612b6cb54b89996d684f381d9214975f9a841b` |
