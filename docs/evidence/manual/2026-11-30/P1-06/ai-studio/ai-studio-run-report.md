# تقرير التحقق التنفيذي في بيئة Google AI Studio — المهمة P1-06 (أمان التنقل وحالة المسودات)

> **تنبيه منهجي إلزامي:** هذا التقرير يوثق **أدلة تنفيذ آلي وتكاملي** داخل بيئة Google AI Studio ضد خادم ASP.NET Core 10 حقيقي وقاعدة بيانات PostgreSQL 18 تجريبية معزولة، **وليس قبولاً بشرياً يدوياً أو إغلاقاً رسمياً للمهمة P1-06 أو للمرحلة الأولى**.

---

## 1. بيانات التشغيل والبيئة

| الحقل | القيمة |
|---|---|
| **معرّف التشغيل (Run ID)** | `p106-aistudio-20261130T1505Z` |
| **التاريخ والوقت (UTC)** | `2026-11-30` (`15:05Z – 15:16Z`) |
| **المرجع البرمجي المسجّل** | `8e565c71b056655701f566fe0bc3618cc97f362c` (PR #321 — بيئة AI Studio لا تحتوي مجلد `.git` محلياً، ويطابق المرجع المثبت في مستندات النسخة) |
| **وضع التشغيل (API)** | `ASPNETCORE_ENVIRONMENT=Development` (`PromoGest.Api` على `http://127.0.0.1:5165`) + خادم Vite معزول على `http://127.0.0.1:4180` |
| **قاعدة البيانات التجريبية المعزولة** | `promogest_p106_20261130` على PostgreSQL 18 عبر مقبس Unix `SQL_HOST` لـ Cloud SQL (بيانات اصطناعية فقط؛ لا توجد بيانات إنتاج أو عملاء حقيقيين) |
| **المتصفح والأداة** | `Chromium` بدون واجهة (`playwright-cli 0.1.22`) |
| **ملفات التعريف المختبرة** | `ar-desktop` (`1440×900`, `rtl`), `ar-mobile` (`390×844`, `rtl`), `fr-desktop` (`1440×900`, `ltr`), `fr-mobile` (`390×844`, `ltr`) |
| **الحسابات الاصطناعية المستخدمة** | `qaadmin` (`SYSTEM_ADMIN`), `qa.director` (`PROJECT_DIRECTOR`), `qa.manager2` (`PROJECT_DIRECTOR`), `qa.finance` (`FINANCE_OFFICER`), `qa.viewer` (`VIEWER`), `qa.inactive` (`FINANCE_OFFICER`, `isActive=false`) |

---

## 2. ملخص النتائج الإجمالي

| البند | العدد |
|---|---|
| **إجمالي البنود** | **20** (`M-01..M-05`, `M-10..M-17`, `M-20..M-23`, `M-30..M-32`) |
| **✅ ناجح** | **19** |
| **❌ فشل** | **0** |
| **⚠️ غير قابل للحكم** | **1** (`M-04`) |

---

## 3. جدول النتائج التفصيلي حسب كل بند

### A. المسارات المحمية (`M-01..M-05`)

| البند | الحكم | وصف النتيجة والأدلة الفعلية | مسار اللقطة |
|---|---|---|---|
| **M-01** | **✅ ناجح** | فتح `/admin/users` و`/admin/audit` و`/admin/diagnostics` و`/organization/parties` بحساب `qa.finance` (`FINANCE_OFFICER`) وكذلك `/admin/users` و`/organization/parties` بحساب `qa.viewer` (`VIEWER`): `canAccessRoute` منع تركيب أي جداول أو حقول أو محتوى محمي (`hasProtectedTable: 0`, `hasProtectedInput: 0`) وعرض تنبيه الرفض فقط. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-01_users-unauthorized.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-01_parties-unauthorized.png` |
| **M-02** | **✅ ناجح** | مراقبة طلبات الشبكة عبر خطاف Playwright (`page.on('request')`) و`performance.getEntriesByType('resource')` أثناء فتح المسارات الأربعة لـ `qa.finance` و`qa.viewer`: **صفر** طلبات قراءة أو كتابة نحو `/api/users` أو `/api/roles` أو `/api/audit-logs` أو `/api/parties` (`forbiddenHits: []`, `perfApiHits: []`). *ملاحظة أمانة:* المتصفح بدون واجهة لا يرسم لوحة F12 DevTools الخارجية داخل لقطة الصفحة، لذا يوثّق الدليل البصري شاشة المنع بينما يثبت رصد Playwright عدم صدور الطلبات. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-02_audit-unauthorized-no-fetch.png` |
| **M-03** | **✅ ناجح** | رسالة الرفض `[role="alert"]` مترجمة وواضحة بالعربية RTL (`ليس لديك صلاحية الوصول...` / `parties.directory.read`) وبالفرنسية LTR (`Vous n’êtes pas autorisé à accéder à cet écran d’administration...`) مع زر العودة لمساحة المؤسسة، دون صفحة بيضاء أو خطأ خام. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-03_refusal-fr-ltr.png` |
| **M-04** | **⚠️ غير قابل للحكم** | في الخادم الحقيقي، يفرض `UserManagementService` قاعدة `SINGLE_SYSTEM_ADMIN_ONLY` (يمنع إنشاء مدير نظام ثانٍ أو تعطيل مدير النظام الوحيد)، ويرفض `AuthService` تسجيل دخول أي حساب `isActive=false` (`AUTH_LOGIN_BLOCKED_INACTIVE` في سجل التدقيق و`401` في واجهة الدخول كما يظهر في اللقطة). لذا لا يمكن إنشاء جلسة متصفح حيّة بحساب مدير نظام غير نشط عبر API الحقيقي؛ تغطية `canAccessRoute` لحالة `isActive=false` متوفرة في اختبارات الوحدة `appContentRouter.test.ts` فقط. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-04_inactive-login-blocked.png` |
| **M-05** | **✅ ناجح** | حساب `qa.director` (`PROJECT_DIRECTOR` — يملك `parties.directory.read` فقط دون `users.manage` أو `audit.read`) فتح `/organization/parties` وبحث عن `"QA Synthetic Party"` بنجاح مع بقاء `/admin/users` محظوراً عليه. وحساب `qaadmin` (`SYSTEM_ADMIN`) فتح `/admin/users` (6 صفوف) و`/admin/audit` (55 حدثاً) و`/admin/diagnostics` بنجاح تام. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-05_parties-authorized-director.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-05_admin-users-authorized.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-05_admin-audit-authorized.png` |

---

### B. حالة المسودات (`M-10..M-17`)

| البند | الحكم | وصف النتيجة والأدلة الفعلية | مسار اللقطة |
|---|---|---|---|
| **M-10** | **✅ ناجح** | تعديل `#ws-name-fr` في `/projects/{p1}/settings` إلى `Projet QA Dirty M10` ومحاولة الانتقال عبر الشريط الجانبي: ظهر مربع التأكيد `توجد تغييرات غير محفوظة` بالخيارات الثلاثة (`حفظ والمتابعة`، `تجاهل التغييرات والمتابعة`، `البقاء هنا`). | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-10_dirty-guard-dialog.png` |
| **M-11** | **✅ ناجح** | اختيار `البقاء هنا`: بقي المسار على `/settings` وبقيت القيمة المعدّلة `Projet QA Dirty M10` محفوظة في الحقل، وأُعيد فتح مربع التأكيد بسلاسة عند المحاولة التالية. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-11_stay-preserves-draft.png` |
| **M-12** | **✅ ناجح** | اختيار `تجاهل التغييرات والمتابعة`: تم الانتقال إلى `/overview` دون أي طلب كتابة (`writesDuringTest: []`)، وعند إعادة فتح `/settings` ظهرت القيمة الأصلية `Projet QA P106 1`. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-12_discard-resets-draft.png` |
| **M-13** | **✅ ناجح** | تعديل `#organization-tradeName` في `/organization/profile` (`Trade QA M13 Back`) ثم ضغط زر الرجوع `Back`: اختيار `البقاء هنا` أبقى المسودة سليمة (`M-13_back-dirty-present.png`)، ثم ضغط `Back` واختيار التجاهل انتقل إلى `/projects` وعند `Forward` عادت الشاشة نظيفة بالبيانات المحفوظة دون المسودة (`M-13_forward-discard-gone.png`). | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-13_back-dirty-present.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-13_forward-discard-gone.png` |
| **M-14** | **✅ ناجح** | تعديل `#ws-name-fr` في `/settings` ثم فتح مبدّل المشاريع (`Ctrl+K`) واختيار `QA-P106-002`: اعترض مربع التأكيد عملية التبديل، وبعد التجاهل تم الانتقال إلى `/projects/{p2}/overview`. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-14_project-switch-dirty-guard.png` |
| **M-15** | **✅ ناجح** | التحقق من المحررات المدمجة الأربعة (`structure` C، `customers` D، `reservations` E، `documents` K): كل محرر فعّل مربع التأكيد بخيارَي البقاء والتجاهل (دون حفظ عام كما هو مصمم)، وأبقى `البقاء هنا` المسودات (`QA-BLD-M15`, `QA Cust M15`, `2030-01-02T12:34`, `QA Doc M15`)، وأتمّ التجاهل الانتقال بصفر طلبات كتابة (`writes: []`). | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-15_embedded-structure.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-15_embedded-customers.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-15_embedded-reservations.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-15_embedded-documents.png` |
| **M-16** | **✅ ناجح** | بعد الكتابة الفعلية بالوحة المفاتيح داخل `#ws-name-fr` (`Projet QA P106 1 M16`) واستدعاء `window.location.reload()`، ظهر تنبيه المتصفح الأصيل `beforeunload` (`Modal state`)، وعند رفض المغادرة (`dialog-dismiss`) بقيت الصفحة في `/settings` والمسودة سليمة. *ملاحظة أمانة:* نافذة `beforeunload` الأصيلة للمتصفح تقع خارج DOM ولا تظهر في لقطة الصفحة. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-16_beforeunload-prompt.png` |
| **M-17** | **✅ ناجح** | حقن فشل نقل (`abort('internetdisconnected')`) على أول طلب `PUT /api/projects/{p1}` عند ضغط `حفظ والمتابعة`: ظهر التنبيه `فشل تحديث إعدادات المشروع.` مع بقاء الحوار مفتوحاً والمسودة سليمة (`M-17_save-failure.png`). بعد إزالة الاعتراض والضغط مرة واحدة لإعادة المحاولة: صدر طلب `PUT` وحيد بنجاح `200 OK` دون أي تكرار وتم الانتقال إلى `/overview` بالقيمة الجديدة ثم أُعيدت القيمة الأصلية. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-17_save-failure.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-17_save-retry-success.png` |

---

### C. سحب الصلاحية (`M-20..M-23`)

| البند | الحكم | وصف النتيجة والأدلة الفعلية | مسار اللقطة |
|---|---|---|---|
| **M-20** | **✅ ناجح** | تثبيت `QA-P106-001` ثم سحب صلاحية `qa.director` عبر `DELETE /api/projects/{p1}/members/{dirId}` (`200 OK`) من سياق إداري منفصل، ثم النقر على بطاقة المشروع المثبتة المخزنة مؤقتاً (دون إعادة تحميل `sameDocPreserved: true`): رد الخادم `403` وأُزيلت البطاقة المثبتة من الواجهة و`pinnedProjectIds`. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-20_revoked-pinned-gone.png` |
| **M-21** | **✅ ناجح** | التحقق من تنظيف `localStorage` (`recentProjectIds: []`, `pinnedProjectIds: []`) وإزالة `QA-P106-001` من مبدّل المشاريع (`Ctrl+K`) فوراً مع بقاء `QA-P106-002` المصرح به فقط. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-21_revoked-recent-cleared.png` |
| **M-22** | **✅ ناجح** | عودة التطبيق تلقائياً إلى `/` وعرض تنبيه سحب الصلاحية (`تم سحب صلاحية الوصول إلى هذا المشروع من حسابك...`) سواء عبر النقر على البطاقة أو فتح الرابط المباشر `/projects/{p1}/overview`. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-22_revoked-returned-home.png` |
| **M-23** | **✅ ناجح** | بعد `page.reload()` الكامل، بقي المسار على `/` ولم تعد بطاقة المشروع المسحوب أو محتواه المحمي للظهور مطلقاً (`p1CountOnHome: 0`, `prefsAfterReload` خالٍ). | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-23_revoked-after-reload.png` |

---

### D. الاتجاهين والاستجابة (`M-30..M-32`)

| البند | الحكم | وصف النتيجة والأدلة الفعلية | مسار اللقطة |
|---|---|---|---|
| **M-30** | **✅ ناجح** | فحص العربية RTL (`lang="ar"`, `dir="rtl"`) على الحاسوب (`1440×900`) والجوال (`390×844`) في النماذج والقائمة الجانبية ومربع التأكيد مع تكديس الأزرار بسلاسة على الجوال. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-30_ar-rtl-desktop.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-30_ar-rtl-mobile.png` |
| **M-31** | **✅ ناجح** | فحص الفرنسية LTR (`lang="fr"`, `dir="ltr"`) على الحاسوب (`1440×900`) والجوال (`390×844`) في النماذج والقائمة الجانبية ومربع `Modifications non enregistrées`. | `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-31_fr-ltr-desktop.png`<br>`docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-31_fr-ltr-mobile.png` |
| **M-32** | **✅ ناجح** | قياس التمرير الأفقي عبر الملفات الأربعة في النماذج والقوائم ومربعات الحوار: `scrollWidth === innerWidth` (`1440/1440` و`390/390`)، `overflowX: false`, `mobileMenuOverflow: false`, `dialogOverflowX: false`, `dialogFitsViewport: true`. | جميع لقطات `M-30` و`M-31` |

---

## 4. سجل التحقق البصري وبصمات SHA-256 للصور

تم فتح ومراجعة كل لقطة شاشة بصرياً وتوثيق بصمتها الرقمية:

| الملف | الحجم (بايت) | SHA-256 |
|---|---|---|
| `M-01_parties-unauthorized.png` | `45735` | `4898e2cd4f84d59528db717f0e6b145a921557c8dec87086695ec4745781f70c` |
| `M-01_users-unauthorized.png` | `43860` | `e65c4e91f8bdb9a3118267c02ed6d154f3885874e5252ee7e8bab5ed86e3215d` |
| `M-02_audit-unauthorized-no-fetch.png` | `43860` | `e65c4e91f8bdb9a3118267c02ed6d154f3885874e5252ee7e8bab5ed86e3215d` |
| `M-03_refusal-fr-ltr.png` | `53755` | `54528fc808ef4d74bf4e422cdca47800066f6d7a42052647e20287e1909f65b9` |
| `M-04_inactive-login-blocked.png` | `32230` | `973dadcc402abd74564a954917bd1c23f386202abf1226f8902b4df8b24a476b` |
| `M-05_admin-audit-authorized.png` | `153092` | `4348444290a000fd29f635616572b273c76b9be48b94d8263d8d2f8a9d919b69` |
| `M-05_admin-users-authorized.png` | `121011` | `6d77f3bea802d49a17ce255fb2d98cfd79b80d19070a417f565d6dec6c3cf660` |
| `M-05_parties-authorized-director.png` | `79383` | `dacc0a18859a10f33d0c2590e9976ae9d0955b345ef838ee6ff9029af1e0b6b2` |
| `M-10_dirty-guard-dialog.png` | `131650` | `5e5750a3484cc4f66ce1640189a877a4b842008d6ecc63b11f3e6bc06abc9546` |
| `M-11_stay-preserves-draft.png` | `131548` | `3caf6c093584e5fb40d90e6f8217be4e8d0b424fdefe87ed14083ca7bffbfed0` |
| `M-12_discard-resets-draft.png` | `130850` | `ef9e6cbb6cc516645e2ff7c1adf557012085cbc5fc31a445cb5b93874298286b` |
| `M-13_back-dirty-present.png` | `81845` | `50ec6231e0925c54f91224d01d949d613721a3b74891f18d0e6322592c064738` |
| `M-13_forward-discard-gone.png` | `77222` | `99b687fd3371d0fcea380ab9589ff502e67c5cce522c4a8adbb804c709a944dd` |
| `M-14_project-switch-dirty-guard.png` | `131556` | `ba5b451b2b7ea0d8933bf6c7ca8055d5e1ef2f7831124699579f07055cca2cac` |
| `M-15_embedded-customers.png` | `112467` | `348b105ec1f336f55efd72992a273ba20050de29741a54b35b624fc5246aad3b` |
| `M-15_embedded-documents.png` | `114453` | `fbafde8e10b0266efcf7e22f8229c904b36442114eba8c90e72b64641c6dbefc` |
| `M-15_embedded-reservations.png` | `112717` | `6637db64cf13de1a08017a6f230164a795842cefed314974ca1c4bfc1af19985` |
| `M-15_embedded-structure.png` | `103048` | `1548cfecbfadf69308bce056af4a421c3fca4c04fbbb1b1546621757623ec72f` |
| `M-16_beforeunload-prompt.png` | `132056` | `de6ce4ead900eaa0f242cb40e1c29dfe9171d40571ac952638f198062f047bb9` |
| `M-17_save-failure.png` | `133516` | `31b9db8b4502639794b15e42fb9e383d6711633e0b8c77d698381ce5c709e959` |
| `M-17_save-retry-success.png` | `119857` | `1aeaa18940726c327f0c41f0f51cc427094aa372ff73b54ad3413e3c7916f52e` |
| `M-20_revoked-pinned-gone.png` | `98238` | `b7493c52fe56e4ac602298b319ede9464b2e529cd3780fd8c3e9edfb470504c6` |
| `M-21_revoked-recent-cleared.png` | `102541` | `2fc2ac1e890c1b749aebd4d8a1027b0547a4e62902ff11127c319f67caaca266` |
| `M-22_revoked-returned-home.png` | `98232` | `dbc3e983c700d5cc6065a6b589aa1e0c8042f987d6078c6db71334b947d11294` |
| `M-23_revoked-after-reload.png` | `93270` | `abcdb8f20b0c00143e58297734f9460ebc1302408d1d580b9ba30546b6d8923b` |
| `M-30_ar-rtl-desktop.png` | `131650` | `5e5750a3484cc4f66ce1640189a877a4b842008d6ecc63b11f3e6bc06abc9546` |
| `M-30_ar-rtl-mobile.png` | `43320` | `da75bbdb0ad585546bca9f51cb284076c453af5d3985613e9e8d533b51ad17c7` |
| `M-31_fr-ltr-desktop.png` | `156896` | `f69763a42607b304ead6d002b042cfdf355ebee2d4a6df9208bebd174507edc8` |
| `M-31_fr-ltr-mobile.png` | `47173` | `5e77f8f564face962c80e34aab25523a0013d597909efe3cdbb541a0777c84a1` |

---

## 5. حدود البيئة والتمييز عن القبول البشري

1. جميع الاختبارات نُفذت داخل حاوية Google AI Studio على قاعدة Cloud SQL PostgreSQL 18 تجريبية مؤقتة (`promogest_p106_20261130`) وببيانات اصطناعية بحتة، ثم أُزيلت القاعدة والعمليات المعزولة بعد انتهاء الاختبار.
2. لا يحتوي هذا التنفيذ على أي تعديل في شيفرة التطبيق (`apps/` أو `src/`).
3. يُعدّ هذا التشغيل **دليلاً تكاملياً وآلياً عبر المتصفح**، ولا يحلّ محل القبول التشغيلي البشري المحلي على بيئة المؤسسة أو قرار إغلاق `P1-06` أو المرحلة الأولى.
