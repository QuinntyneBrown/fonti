// @ts-check
const eslint = require('@eslint/js');
const { defineConfig } = require('eslint/config');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');

const featureLibraries = ['dashboard', 'sources', 'jobs', 'campaigns', 'tags', 'profiles', 'settings'];
const onlyApiCallsTheApi = {
  name: '@angular/common/http',
  message: 'Only @fonti/api calls the API.',
};

module.exports = defineConfig([
  { ignores: ['dist/**', 'node_modules/**', 'e2e/test-results/**', 'e2e/playwright-report/**'] },
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      tseslint.configs.recommended,
      tseslint.configs.stylistic,
      angular.configs.tsRecommended,
    ],
    processor: angular.processInlineTemplates,
    rules: {
      '@angular-eslint/directive-selector': [
        'error',
        { type: 'attribute', prefix: 'fn', style: 'camelCase' },
      ],
      '@angular-eslint/component-selector': [
        'error',
        { type: 'element', prefix: 'fn', style: 'kebab-case' },
      ],
    },
  },
  {
    files: ['**/*.html'],
    extends: [angular.configs.templateRecommended, angular.configs.templateAccessibility],
    rules: {},
  },
  // Feature libraries import only @fonti/api and @fonti/components, never each other (AGENTS.md).
  ...featureLibraries.map((library) => ({
    files: [`projects/${library}/**/*.ts`],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: [onlyApiCallsTheApi],
          patterns: [
            {
              group: featureLibraries
                .filter((other) => other !== library)
                .map((other) => `@fonti/${other}`),
              message: 'Feature libraries import only @fonti/api and @fonti/components.',
            },
            {
              group: ['**/projects/**', '../../*'],
              message: 'Import other libraries through their @fonti/ path.',
            },
          ],
        },
      ],
    },
  })),
  // Only @fonti/api calls the API.
  {
    files: ['projects/fonti/**/*.ts', 'projects/components/**/*.ts'],
    rules: { 'no-restricted-imports': ['error', { paths: [onlyApiCallsTheApi] }] },
  },
  // Browser tests check behaviour against the faked API, and wait on what the user sees.
  {
    files: ['e2e/tests/**/*.ts'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: [
            { name: '@playwright/test', message: 'Import test and expect from ../fixtures/api.' },
          ],
        },
      ],
      'no-restricted-syntax': [
        'error',
        {
          selector: "CallExpression[callee.property.name='waitForTimeout']",
          message: 'Wait for something the user sees, with expect(locator).',
        },
        {
          selector:
            "CallExpression[callee.object.name='test'][callee.property.name=/^(only|skip|fixme)$/]",
          message: 'Commit no focused or skipped tests.',
        },
      ],
    },
  },
]);
