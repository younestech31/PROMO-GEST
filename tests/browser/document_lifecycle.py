"""P2-01 K-Min lifecycle browser acceptance on isolated PostgreSQL 18 HTTPS CI fixtures.

Exercises the actual ASP.NET Core API and React SPA in AR/FR desktop/mobile profiles.
All rows, users, documents and passwords are synthetic and disposable. These automated
checks do not replace owner/operator manual visual acceptance in the Manual Verification
Register and do not enable K-Full retention policy or statutory rules.
"""
import hashlib
import json
import secrets
from urllib.parse import urlsplit

from playwright.sync_api import expect

from project_budget import mutation
from organization_permissions import sql

TAB = {
    "ar": "تحرير البيانات الوصفية والأرشفة المرنة",
    "fr": "Édition métadonnées & archivage souple",
}
UPLOAD_BUTTON = {"ar": "رفع الوثيقة", "fr": "Téléverser"}
UPLOAD_CATEGORY = {"ar": "تصنيف الوثيقة", "fr": "Catégorie"}
UPLOAD_SENSITIVITY = {"ar": "حساسية الوثيقة", "fr": "Sensibilité du document"}
UPLOAD_DESCRIPTION = {"ar": "وصف مختصر (اختياري)", "fr": "Description (facultative)"}
EDIT_BUTTON = {"ar": "تحرير البيانات الوصفية", "fr": "Modifier les métadonnées"}
ARCHIVE_BUTTON = {"ar": "أرشفة", "fr": "Archiver"}
RESTORE_BUTTON = {"ar": "استعادة", "fr": "Restaurer"}
SAVE_BUTTON = {"ar": "حفظ التعديلات", "fr": "Enregistrer"}
ARCHIVE_CONFIRM = {"ar": "تأكيد الأرشفة", "fr": "Confirmer l’archivage"}
RESTORE_CONFIRM = {"ar": "تأكيد الاستعادة", "fr": "Confirmer la restauration"}
SHOW_ARCHIVED = {"ar": "عرض الوثائق المؤرشفة", "fr": "Afficher les documents archivés"}
HARD_DELETE_COPY = {
    "ar": "الحذف الفعلي غير مدعوم إطلاقًا.",
    "fr": "La suppression définitive n’est jamais proposée.",
}


def _upload(page, base, project_id, lang, filename, category, identity, content, description):
    endpoint = f"/api/projects/{project_id}/documents"
    page.goto(f"{base}/projects/{project_id}/documents")
    form = page.locator("form").filter(has=page.locator("#project-document-file"))
    # Label-scoped structural locators: wrapping <label> elements include option
    # and helper text in Playwright's label text, so exact get_by_label cannot
    # match these controls reliably.
    form.locator("label").filter(has_text=UPLOAD_CATEGORY[lang]).locator("select").select_option(category)
    form.locator("label").filter(has_text=UPLOAD_SENSITIVITY[lang]).locator("select").select_option(
        "identity" if identity else "general"
    )
    form.get_by_label(UPLOAD_DESCRIPTION[lang], exact=True).fill(description)
    form.locator("#project-document-file").set_input_files({
        "name": filename, "mimeType": "text/plain", "buffer": content,
    })
    with page.expect_response(
        lambda response: response.request.method == "POST"
        and urlsplit(response.url).path == endpoint
    ) as upload_response:
        form.get_by_role("button", name=UPLOAD_BUTTON[lang], exact=True).click()
    response = upload_response.value
    assert response.status == 201, f"synthetic K-Min upload rejected ({response.status})"
    result = response.json()
    assert result["isCustomerIdentitySensitive"] is identity
    expect(page.get_by_role("article").filter(has_text=filename)).to_have_count(1)
    return result


def _create_member(admin_context, browser, base, viewport, project_id, lang, role_code,
                   role_in_project, flags, username_suffix):
    temporary_password = "Qa9!" + secrets.token_urlsafe(14)
    permanent_password = "KminPersonal2026!" + secrets.token_urlsafe(14)
    username = f"kmin.{username_suffix}"
    created = mutation(admin_context.request, "post", "/api/users", {
        "username": username,
        "fullName": f"QA K-Min {username_suffix}",
        "email": f"{username_suffix}@example.invalid",
        "phone": None,
        "password": temporary_password,
        "preferredLanguage": lang,
        "roleCodes": [role_code],
    })
    assert created.status == 201, f"synthetic member creation failed ({created.status})"
    user_id = created.json()["id"]
    assigned = mutation(admin_context.request, "put", f"/api/projects/{project_id}/members", {
        "userId": user_id,
        "roleInProject": role_in_project,
        "canViewFinancials": flags["financial"],
        "canManageSales": flags["sales"],
        "canManageConstruction": flags["construction"],
        "canManageDocuments": flags["documents"],
    })
    assert assigned.status == 200, f"synthetic project membership failed ({assigned.status})"

    context = browser.new_context(
        base_url=base, viewport=viewport, ignore_https_errors=True,
        user_agent=f"PROMOGEST-P2-01-{username_suffix}-{lang}-{viewport['width']}",
    )
    first_login = mutation(context.request, "post", "/api/auth/login", {
        "usernameOrEmail": username, "password": temporary_password,
    })
    assert first_login.status == 200, f"temporary QA account login failed ({first_login.status})"
    rotate = mutation(context.request, "post", "/api/auth/change-password", {
        "currentPassword": temporary_password, "newPassword": permanent_password,
    })
    assert rotate.status == 204, f"mandatory QA password rotation failed ({rotate.status})"
    assert context.request.get("/api/auth/me").status == 401
    permanent_login = mutation(context.request, "post", "/api/auth/login", {
        "usernameOrEmail": username, "password": permanent_password,
    })
    assert permanent_login.status == 200, f"permanent QA account login failed ({permanent_login.status})"
    assert context.request.get("/api/auth/me").status == 200
    return context, user_id


def _find_document(items, file_id):
    return next(item for item in items if item["id"] == file_id)


def run_document_lifecycle(browser, admin_context, base, lang, device, viewport, out, project_id):
    if (lang not in ("ar", "fr") or device not in ("desktop", "mobile")
            or base != "https://staging.promogest.test:8443"):
        raise RuntimeError("P2-01 browser checks require the disposable four-profile HTTPS fixture")
    errors = []
    checks = {}
    project_id = str(project_id)
    documents_url = f"/api/projects/{project_id}/documents"
    admin_page = admin_context.new_page()
    # Navigate before asserting rendered document attributes: a fresh page is
    # about:blank, whose <html> element carries no lang/dir attributes.
    admin_page.goto(f"{base}/projects/{project_id}/documents")
    expect(admin_page.locator("html")).to_have_attribute("lang", lang)
    expect(admin_page.locator("html")).to_have_attribute("dir", "rtl" if lang == "ar" else "ltr")
    admin_page.on("pageerror", lambda _: errors.append(True))
    engineer_context = None
    engineer_page = None
    try:
        # One synthetic document manager without financial/KYC privileges.
        engineer_context, engineer_id = _create_member(
            admin_context, browser, base, viewport, project_id, lang,
            "SITE_ENGINEER", "SiteSupervisor",
            {"financial": False, "sales": False, "construction": False, "documents": True},
            "engineer",
        )
        engineer_page = engineer_context.new_page()
        engineer_page.on("pageerror", lambda _: errors.append(True))

        general_content = b"PROMO GEST synthetic general document for P2-01 lifecycle.\n"
        identity_content = b"SYNTHETIC QA IDENTITY DOCUMENT - NOT A REAL PERSON.\n"
        general_name = "p2-01-general.txt"
        identity_name = "p2-01-identity.txt"

        general = _upload(
            admin_page, base, project_id, lang, general_name, "Other", False,
            general_content, "P2-01 initial description",
        )
        identity = _upload(
            admin_page, base, project_id, lang, identity_name, "Other", True,
            identity_content, "P2-01 synthetic identity fixture",
        )
        general_id, identity_id = general["id"], identity["id"]
        checks["synthetic_general_and_identity_documents_uploaded"] = True

        # M-01: metadata is mutable, retention class is manual/non-authoritative,
        # SHA remains unchanged, and an open stale browser draft cannot overwrite
        # a concurrent server update.
        admin_page.get_by_role("button", name=TAB[lang], exact=True).click()
        general_row = admin_page.get_by_role("article").filter(has_text=general_name)
        expect(general_row).to_have_count(1)
        general_row.get_by_role("button", name=EDIT_BUTTON[lang], exact=True).click()
        metadata_form = admin_page.locator(
            'form[aria-label="نموذج دورة حياة الوثيقة"]' if lang == "ar"
            else 'form[aria-label="Formulaire du cycle de vie du document"]'
        )
        metadata_form.get_by_label("الوصف" if lang == "ar" else "Description", exact=True).fill(
            "P2-01 metadata updated"
        )
        retention = metadata_form.locator("label").filter(
            has_text="صنف الاحتفاظ" if lang == "ar" else "Classe de rétention"
        ).locator("input")
        retention.fill("manual-review-only")
        with admin_page.expect_response(
            lambda response: response.request.method == "PUT"
            and response.url.endswith(f"/api/projects/{project_id}/documents/{general_id}")
        ) as metadata_saved:
            metadata_form.get_by_role("button", name=SAVE_BUTTON[lang], exact=True).click()
        assert metadata_saved.value.status == 200
        expect(admin_page.get_by_role("status").filter(has_text=general_name)).to_be_visible()
        persisted = _find_document(admin_context.request.get(documents_url).json(), general_id)
        assert persisted["description"] == "P2-01 metadata updated"
        assert persisted["retentionClass"] == "manual-review-only"
        assert persisted["sha256Checksum"] == general["sha256Checksum"]

        # Re-open and hold a stale client form while a separate authorized request
        # advances ConcurrencyStamp. The UI must surface the conflict and preserve
        # the winning value rather than silently retry or overwrite it.
        general_row = admin_page.get_by_role("article").filter(has_text=general_name)
        general_row.get_by_role("button", name=EDIT_BUTTON[lang], exact=True).click()
        metadata_form = admin_page.locator(
            'form[aria-label="نموذج دورة حياة الوثيقة"]' if lang == "ar"
            else 'form[aria-label="Formulaire du cycle de vie du document"]'
        )
        description_input = metadata_form.get_by_label(
            "الوصف" if lang == "ar" else "Description", exact=True
        )
        description_input.fill("stale browser draft must not win")
        latest = _find_document(admin_context.request.get(documents_url).json(), general_id)
        concurrent = mutation(admin_context.request, "put",
                              f"{documents_url}/{general_id}", {
            "description": "concurrent server winner",
            "category": "Other",
            "retentionClass": "manual-review-only",
            "expectedConcurrencyStamp": latest["concurrencyStamp"],
        })
        assert concurrent.status == 200
        with admin_page.expect_response(
            lambda response: response.request.method == "PUT"
            and response.url.endswith(f"/api/projects/{project_id}/documents/{general_id}")
        ) as stale_response:
            metadata_form.get_by_role("button", name=SAVE_BUTTON[lang], exact=True).click()
        assert stale_response.value.status == 409
        assert stale_response.value.json()["code"] == "FILE_STALE_METADATA_UPDATE"
        expect(admin_page.get_by_role("alert")).to_be_visible()
        latest = _find_document(admin_context.request.get(documents_url).json(), general_id)
        assert latest["description"] == "concurrent server winner"
        assert latest["sha256Checksum"] == general["sha256Checksum"]
        assert int(sql(
            "SELECT count(*) FROM audit_logs WHERE event_type='FILE_METADATA_UPDATED'"
        )) >= 2
        checks["M01_metadata_retention_integrity_and_stale_cas_conflict"] = True
        admin_page.screenshot(path=out / "p2-01-m01-metadata-cas.png")

        # M-02: a document manager without CanViewFinancials cannot reclassify
        # general content into the restricted Financial category; refusal is audited.
        engineer_page.goto(f"{base}/projects/{project_id}/documents")
        engineer_page.get_by_role("button", name=TAB[lang], exact=True).click()
        engineer_row = engineer_page.get_by_role("article").filter(has_text=general_name)
        expect(engineer_row).to_have_count(1)
        engineer_row.get_by_role("button", name=EDIT_BUTTON[lang], exact=True).click()
        engineer_form = engineer_page.locator(
            'form[aria-label="نموذج دورة حياة الوثيقة"]' if lang == "ar"
            else 'form[aria-label="Formulaire du cycle de vie du document"]'
        )
        engineer_form.get_by_label("الوصف" if lang == "ar" else "Description", exact=True).fill(
            "P2-01 unauthorized category change"
        )
        engineer_form.locator("label").filter(
            has_text="تصنيف الوثيقة" if lang == "ar" else "Catégorie"
        ).locator("select").select_option("Financial")
        before_denied = int(sql(
            "SELECT count(*) FROM audit_logs WHERE event_type='FILE_RECLASSIFY_DENIED'"
        ))
        with engineer_page.expect_response(
            lambda response: response.request.method == "PUT"
            and response.url.endswith(f"/api/projects/{project_id}/documents/{general_id}")
        ) as denied_reclassification:
            engineer_form.get_by_role("button", name=SAVE_BUTTON[lang], exact=True).click()
        assert denied_reclassification.value.status == 403
        assert denied_reclassification.value.json()["code"] == "FILE_RECLASSIFY_DENIED"
        expect(engineer_page.get_by_role("alert")).to_be_visible()
        after_denied = int(sql(
            "SELECT count(*) FROM audit_logs WHERE event_type='FILE_RECLASSIFY_DENIED'"
        ))
        assert after_denied == before_denied + 1
        latest = _find_document(admin_context.request.get(documents_url).json(), general_id)
        assert latest["category"] == "Other"
        assert latest["description"] == "concurrent server winner"
        checks["M02_target_category_gate_denial_and_audit"] = True
        engineer_page.screenshot(path=out / "p2-01-m02-reclassification-denied.png")

        # M-03: required reason, soft archive, default-list exclusion, explicit
        # authorized archived listing and restore preserve the exact file bytes.
        admin_page.get_by_role("button", name=TAB[lang], exact=True).click()
        general_row = admin_page.get_by_role("article").filter(has_text=general_name)
        general_row.get_by_role("button", name=ARCHIVE_BUTTON[lang], exact=True).click()
        archive_form = admin_page.locator(
            'form[aria-label="نموذج دورة حياة الوثيقة"]' if lang == "ar"
            else 'form[aria-label="Formulaire du cycle de vie du document"]'
        )
        reason_label = "سبب الأرشفة (مطلوب)" if lang == "ar" else "Motif de l’archivage (obligatoire)"
        expect(archive_form.get_by_text(reason_label, exact=True)).to_be_visible()
        archive_form.locator("textarea").fill("")
        before_requests = int(sql(
            "SELECT count(*) FROM audit_logs WHERE event_type='FILE_ARCHIVED'"
        ))
        archive_form.get_by_role("button", name=ARCHIVE_CONFIRM[lang], exact=True).click()
        expect(admin_page.get_by_role("alert")).to_be_visible()
        assert int(sql(
            "SELECT count(*) FROM audit_logs WHERE event_type='FILE_ARCHIVED'"
        )) == before_requests

        archive_form.locator("textarea").fill("Synthetic CI lifecycle archive")
        with admin_page.expect_response(
            lambda response: response.request.method == "POST"
            and response.url.endswith(f"/api/projects/{project_id}/documents/{general_id}/archive")
        ) as archived:
            archive_form.get_by_role("button", name=ARCHIVE_CONFIRM[lang], exact=True).click()
        assert archived.value.status == 200
        expect(admin_page.get_by_role("article").filter(has_text=general_name)).to_have_count(0)
        assert general_id not in {
            item["id"] for item in admin_context.request.get(documents_url).json()
        }
        archived_list = admin_context.request.get(documents_url + "?includeArchived=true")
        assert archived_list.status == 200
        archived_item = _find_document(archived_list.json(), general_id)
        assert archived_item["lifecycleState"] == "Archived"
        assert archived_item["sha256Checksum"] == general["sha256Checksum"]
        assert admin_page.get_by_label(SHOW_ARCHIVED[lang], exact=True).count() == 1
        admin_page.get_by_label(SHOW_ARCHIVED[lang], exact=True).check()
        general_row = admin_page.get_by_role("article").filter(has_text=general_name)
        expect(general_row).to_contain_text("مؤرشف" if lang == "ar" else "Archivé")
        general_row.get_by_role("button", name=RESTORE_BUTTON[lang], exact=True).click()
        restore_form = admin_page.locator(
            'form[aria-label="نموذج دورة حياة الوثيقة"]' if lang == "ar"
            else 'form[aria-label="Formulaire du cycle de vie du document"]'
        )
        restore_label = "سبب الاستعادة (مطلوب)" if lang == "ar" else "Motif de la restauration (obligatoire)"
        expect(restore_form.get_by_text(restore_label, exact=True)).to_be_visible()
        restore_form.locator("textarea").fill("Synthetic CI lifecycle restore")
        with admin_page.expect_response(
            lambda response: response.request.method == "POST"
            and response.url.endswith(f"/api/projects/{project_id}/documents/{general_id}/restore")
        ) as restored:
            restore_form.get_by_role("button", name=RESTORE_CONFIRM[lang], exact=True).click()
        assert restored.value.status == 200
        expect(admin_page.get_by_role("article").filter(has_text=general_name)).to_contain_text(
            "نشط" if lang == "ar" else "Actif"
        )
        downloaded = admin_context.request.get(f"{documents_url}/{general_id}/download")
        assert downloaded.status == 200
        assert hashlib.sha256(downloaded.body()).hexdigest() == general["sha256Checksum"]
        checks["M03_required_reason_soft_archive_restore_and_sha256"] = True
        admin_page.screenshot(path=out / "p2-01-m03-restored.png")

        # Start a second archive episode after proving restore so the later
        # includeArchived denial is tested against a real archived row.
        active_general = _find_document(admin_context.request.get(documents_url).json(), general_id)
        rearchive = mutation(admin_context.request, "post",
                             f"{documents_url}/{general_id}/archive", {
            "reason": "Synthetic CI archived-list authorization fixture",
            "expectedConcurrencyStamp": active_general["concurrencyStamp"],
        })
        assert rearchive.status == 200
        assert general_id not in {
            item["id"] for item in admin_context.request.get(documents_url).json()
        }
        assert general_id in {
            item["id"] for item in
            admin_context.request.get(documents_url + "?includeArchived=true").json()
        }

        engineer_archived_list = engineer_context.request.get(documents_url + "?includeArchived=true")
        assert engineer_archived_list.status == 200
        assert general_id in {item["id"] for item in engineer_archived_list.json()}
        checks["M03_document_manager_can_list_archived_documents"] = True

        # M-04: hard delete has no UI action; API returns stable 405 and the UI
        # explicitly explains that archive is the supported reversible action.
        admin_page.get_by_role("button", name=TAB[lang], exact=True).click()
        expect(admin_page.get_by_text(HARD_DELETE_COPY[lang], exact=False)).to_be_visible()
        csrf = admin_context.request.get("/api/auth/csrf")
        assert csrf.status == 200 and csrf.headers.get("x-csrf-token")
        hard_delete = admin_context.request.delete(
            f"{documents_url}/{general_id}",
            headers={"X-CSRF-TOKEN": csrf.headers["x-csrf-token"]},
        )
        assert hard_delete.status == 405
        assert hard_delete.json()["code"] == "FILE_HARD_DELETE_NOT_SUPPORTED"
        assert admin_page.get_by_role("button", name="حذف" if lang == "ar" else "Supprimer", exact=False).count() == 0
        checks["M04_hard_delete_405_and_no_destructive_ui_action"] = True

        # M-05: identity files are invisible and unreadable to SITE_ENGINEER
        # (no customers.read); update/archive/download all refuse and audit.
        engineer_page.goto(f"{base}/projects/{project_id}/documents")
        engineer_page.get_by_role("button", name=TAB[lang], exact=True).click()
        identity_row = admin_page.get_by_role("article").filter(has_text=identity_name)
        expect(identity_row).to_have_count(1)
        before_identity_denials = int(sql(
            "SELECT count(*) FROM audit_logs WHERE event_type='ACCESS_DENIED'"
        ))
        engineer_docs = engineer_context.request.get(documents_url)
        assert engineer_docs.status == 200
        assert identity_id not in {item["id"] for item in engineer_docs.json()}
        identity_download = engineer_context.request.get(f"{documents_url}/{identity_id}/download")
        assert identity_download.status == 403
        assert identity_download.json()["code"] == "PROJECT_DOCUMENT_ACCESS_DENIED"
        identity_update = mutation(engineer_context.request, "put",
                                   f"{documents_url}/{identity_id}", {
            "description": "unauthorized synthetic identity metadata edit",
            "category": "Other",
            "retentionClass": None,
            "expectedConcurrencyStamp": identity["concurrencyStamp"],
        })
        assert identity_update.status == 403
        assert identity_update.json()["code"] == "PROJECT_DOCUMENT_ACCESS_DENIED"
        identity_archive = mutation(engineer_context.request, "post",
                                    f"{documents_url}/{identity_id}/archive", {
            "reason": "unauthorized synthetic identity archive",
            "expectedConcurrencyStamp": identity["concurrencyStamp"],
        })
        assert identity_archive.status == 403
        assert identity_archive.json()["code"] == "PROJECT_DOCUMENT_ACCESS_DENIED"
        after_identity_denials = int(sql(
            "SELECT count(*) FROM audit_logs WHERE event_type='ACCESS_DENIED'"
        ))
        assert after_identity_denials >= before_identity_denials + 3
        identity_admin = _find_document(admin_context.request.get(documents_url).json(), identity_id)
        assert identity_admin["isCustomerIdentitySensitive"] is True
        assert identity_admin["lifecycleState"] == "Active"
        checks["M05_customers_read_identity_isolation_download_mutations_and_audit"] = True
        engineer_page.screenshot(path=out / "p2-01-m05-identity-hidden.png")

        # After the KYC write/read denials have been proven, remove only the
        # document-management capability while keeping the project membership
        # and files.read permission. Archived-list elevation must now be refused.
        capability_removed = mutation(admin_context.request, "put",
                                      f"/api/projects/{project_id}/members", {
            "userId": engineer_id,
            "roleInProject": "SiteSupervisor",
            "canViewFinancials": False,
            "canManageSales": False,
            "canManageConstruction": False,
            "canManageDocuments": False,
        })
        assert capability_removed.status == 200
        engineer_page.goto(f"{base}/projects/{project_id}/documents")
        expect(engineer_page.get_by_label(SHOW_ARCHIVED[lang], exact=True)).to_have_count(0)
        include_archived_denied = engineer_context.request.get(documents_url + "?includeArchived=true")
        assert include_archived_denied.status == 403
        assert include_archived_denied.json()["code"] == "FILE_ARCHIVE_LIST_FORBIDDEN"
        checks["M03_include_archived_requires_document_management"] = True

        assert not errors
        report = {
            "profile": f"{lang}-{device}",
            "status": "PASS",
            "checks": checks,
            "scope": "Automated disposable PostgreSQL 18 + ASP.NET Core 10 HTTPS browser checks; not manual owner/operator acceptance",
        }
        (out / "p2-01-document-lifecycle.json").write_text(
            json.dumps(report, indent=2) + "\n"
        )
        return {f"p2_01_{name.lower()}": value for name, value in checks.items()}
    finally:
        admin_page.close()
        if engineer_page is not None:
            engineer_page.close()
        if engineer_context is not None:
            engineer_context.close()
