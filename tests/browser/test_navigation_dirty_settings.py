"""Offline CI target/UUID guards; no browser, API or database execution."""
import os
import unittest
from unittest.mock import patch

from navigation_dirty_settings import run_navigation_dirty_settings


class DirtySettingsSafetyTests(unittest.TestCase):
    def test_rejects_non_disposable_targets_before_io(self):
        valid = {'GITHUB_ACTIONS': 'true', 'PGHOST': '127.0.0.1', 'PGDATABASE': 'p0_ar_desktop'}
        for env, base, fixture in (
            ({}, 'http://127.0.0.1:5173', 'phase0'),
            ({**valid, 'PGDATABASE': 'organization'}, 'http://127.0.0.1:5173', 'phase0'),
            ({**valid, 'PGHOST': 'remote'}, 'http://127.0.0.1:5173', 'phase0'),
            (valid, 'https://external.example.invalid', 'phase0'),
            (valid, 'http://127.0.0.1:5173', 'unknown'),
            (valid, 'https://staging.promogest.test:8443', 'staging'),
        ):
            with self.subTest(env=env, base=base, fixture=fixture), patch.dict(os.environ, env, clear=True):
                with self.assertRaisesRegex(RuntimeError, 'disposable four-profile CI fixture'):
                    run_navigation_dirty_settings(None, None, None, base, 'ar', 'desktop', None, None,
                                                  fixture=fixture)

    def test_rejects_malformed_ids_before_io(self):
        valid = {'GITHUB_ACTIONS': 'true', 'PGHOST': '127.0.0.1', 'PGDATABASE': 'p0_ar_desktop'}
        with patch.dict(os.environ, valid, clear=True), self.assertRaises(ValueError):
            run_navigation_dirty_settings(None, None, None, 'http://127.0.0.1:5173', 'ar', 'desktop',
                                          None, 'not-a-uuid')

    def test_logout_discard_is_a_distinct_no_write_session_revocation_branch(self):
        from pathlib import Path
        helper = Path(__file__).with_name('navigation_dirty_settings.py').read_text()
        self.assertIn("actor_credentials=None", helper)
        self.assertIn("usernameOrEmail': actor_credentials[0]", helper)
        self.assertIn("password': actor_credentials[1]", helper)
        relogin_position = helper.index("relogin = mutation(actor_ctx.request")
        sentinel_position = helper.index(
            "p06_page.evaluate('key => { window[key] = true; }', marker)",
            relogin_position,
        )
        draft_position = helper.index("expect(editor).to_have_value(saved_draft)", sentinel_position)
        self.assertLess(relogin_position, sentinel_position)
        self.assertLess(sentinel_position, draft_position)
        self.assertIn("with p06_page.expect_response('**/api/auth/logout') as discarded_logout:", helper)
        self.assertIn("assert discarded_logout.value.status == 204", helper)
        self.assertIn("guard.get_by_role('button', name=discard, exact=True).click()", helper)
        self.assertIn("checks['logout_discard_drops_draft_and_revokes_only_actor_session'] = True", helper)
        self.assertIn("assert stored_name() == saved_draft", helper)
        self.assertIn("assert admin_ctx.request.get('/api/auth/me').status == 200", helper)
        self.assertIn("p1-06-dirty-logout-discard.png", helper)

    def test_requires_ephemeral_actor_credentials_before_browser_or_api_io(self):
        from uuid import uuid4
        valid = {'GITHUB_ACTIONS': 'true', 'PGHOST': '127.0.0.1', 'PGDATABASE': 'p0_ar_desktop'}
        with patch.dict(os.environ, valid, clear=True):
            with self.assertRaisesRegex(ValueError, 'in-memory CI actor credentials'):
                run_navigation_dirty_settings(None, None, None, 'http://127.0.0.1:5173',
                                              'ar', 'desktop', None, str(uuid4()))


    def test_uses_canonical_settings_labels(self):
        from pathlib import Path
        root = Path(__file__).resolve().parents[2]
        registry = (root / 'apps/local-web/src/app/routeRegistry.ts').read_text()
        helper = Path(__file__).with_name('navigation_dirty_settings.py').read_text()
        for label in ('الإعدادات والفريق', 'Paramètres & équipe', 'ملخص المشروع', 'Synthèse projet'):
            self.assertIn(label, registry)
            self.assertIn(label, helper)


if __name__ == '__main__':
    unittest.main()
