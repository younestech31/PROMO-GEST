import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';

function readSource(relativePath: string): string {
  return readFileSync(new URL(relativePath, import.meta.url), 'utf8');
}

test('project switching has one persistent entry point in the global ERP header', () => {
  const shell = readSource('../app/ErpShellLayout.tsx');
  const identity = readSource('../shared/components/ProjectIdentityStrip.tsx');
  const workspace = readSource('../modules/module-b-projects/pages/ProjectWorkspaceView.tsx');
  const app = readSource('../app/App.tsx');
  const routeRegistry = readSource('../app/routeRegistry.ts');
  const overview = readSource('../modules/module-a-organization/pages/OverviewView.tsx');

  assert.equal((shell.match(/onClick=\{onOpenSwitcher\}/g) ?? []).length, 1);
  assert.doesNotMatch(shell, /onOpenSwitcher\(\)/, 'the sidebar must not open a second switcher');
  assert.doesNotMatch(identity, /onOpenSwitcher|ArrowLeftRight|تبديل المشروع/);
  assert.doesNotMatch(workspace, /onOpenSwitcher|Active Project Tab Bar|WORKSPACE_TABS\.map\(/);

  const workspaceInvocation = app.match(/<ProjectWorkspaceView[\s\S]*?\/>/)?.[0] ?? '';
  assert.notEqual(workspaceInvocation, '', 'App must render the project workspace');
  assert.doesNotMatch(workspaceInvocation, /onOpenSwitcher=/);
  assert.match(shell, /aria-haspopup="dialog"/);
  assert.match(shell, /title=\{activeRoute\.kind === 'project'/);
  assert.match(routeRegistry, /!event\.altKey &&/);
  assert.match(routeRegistry, /!event\.shiftKey &&/);
  assert.match(routeRegistry, /event\.code === 'KeyK'/);
  assert.match(app, /session &&[\s\S]*setupState\?\.isInitialized[\s\S]*!session\.user\.mustChangePasswordAtNextLogin/);
  assert.match(app, /if \(!session \|\| !setupState\?\.isInitialized \|\| session\.user\.mustChangePasswordAtNextLogin\)/);
  assert.doesNotMatch(overview, /onOpenSwitcher|ProjectNavigationPreferences|continueProjects|المتابعة في مشروع عقاري|Continue in Project/);
  assert.match(overview, /primaryProjectId/);
  const organizationTargetIndex = overview.indexOf('mod.orgTargetRoute');
  const projectTargetIndex = overview.indexOf('mod.projectSection && primaryProjectId');
  assert.ok(
    organizationTargetIndex >= 0 && organizationTargetIndex < projectTargetIndex,
    'organization target routes must keep precedence over project-section fallback'
  );
  assert.match(overview, /mod.projectSection\s*\?\s*\{\s*kind: 'org', section: 'projects'/);
});

test('the sidebar is the only project-section menu and the switcher owns the compact project identity summary', () => {
  const shell = readSource('../app/ErpShellLayout.tsx');
  const switcher = readSource('../modules/module-b-projects/components/ProjectSwitcherModal.tsx');
  const workspace = readSource('../modules/module-b-projects/pages/ProjectWorkspaceView.tsx');

  assert.equal((shell.match(/PROJECT_ROUTE_META\.map\(/g) ?? []).length, 1);
  assert.doesNotMatch(workspace, /<ProjectIdentityStrip\b/, 'the large identity card must not occupy workspace content');
  assert.match(workspace, /Section PageHeader/);
  assert.match(workspace, /<PageHeader/);
  assert.match(switcher, /secondaryName/);
  assert.match(switcher, /actualBuildingsCount/);
  assert.match(switcher, /plannedBlocksCount/);
  assert.match(switcher, /actualUnitsCount/);
  assert.match(switcher, /plannedUnitsCount/);
  assert.match(switcher, /onTogglePin/);
  assert.match(switcher, /onBrowseDirectory/);
});
