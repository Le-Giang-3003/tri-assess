import js from '@eslint/js';
import reactHooks from 'eslint-plugin-react-hooks';
import reactRefresh from 'eslint-plugin-react-refresh';
import simpleImportSort from 'eslint-plugin-simple-import-sort';
import globals from 'globals';
import tseslint from 'typescript-eslint';

export default tseslint.config(
  {
    ignores: [
      'dist',
      'coverage',
      'playwright-report',
      'test-results',
      'node_modules',
      // Component do `npx shadcn add` sinh ra — không sửa tay nên không lint.
      // Xoá dòng này nếu nhóm quyết định tự bảo trì chúng.
      'src/components/ui/**',
    ],
  },

  // ── Nguồn của app: bật rule CẦN type information ────────────────────────────
  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, tseslint.configs.recommendedTypeChecked],
    languageOptions: {
      ecmaVersion: 2023,
      globals: globals.browser,
      parserOptions: {
        // Đọc tsconfig.app.json / tsconfig.node.json qua project references.
        projectService: true,
        tsconfigRootDir: import.meta.dirname,
      },
    },
    plugins: { 'simple-import-sort': simpleImportSort },
    rules: {
      // `verbatimModuleSyntax: true` ở tsconfig nên import type PHẢI ghi rõ
      // `import type`, nếu không bundler giữ lại import rỗng lúc runtime.
      '@typescript-eslint/consistent-type-imports': [
        'error',
        { prefer: 'type-imports', fixStyle: 'inline-type-imports' },
      ],

      // Biến bỏ không dùng: cho phép đặt tên `_foo` để cố ý bỏ qua.
      '@typescript-eslint/no-unused-vars': [
        'error',
        { argsIgnorePattern: '^_', varsIgnorePattern: '^_', caughtErrorsIgnorePattern: '^_' },
      ],

      // Thứ tự import do lint ép, không do thói quen từng người.
      'simple-import-sort/imports': [
        'error',
        {
          groups: [
            ['^\\u0000'], // side-effect: import './styles.css'
            ['^node:'], // builtin của Node
            ['^@?\\w'], // package ngoài
            ['^@/'], // nội bộ, qua alias
            ['^\\.'], // tương đối
          ],
        },
      ],
      'simple-import-sort/exports': 'error',

      // Ép dùng alias `@/` thay vì leo nhiều tầng `../../../`.
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['../../*'],
              message: "Leo quá một tầng thì dùng alias '@/...' cho dễ đọc và dễ di chuyển file.",
            },
          ],
        },
      ],

      // `console.log` sót lại là rác; cảnh báo chứ không chặn.
      'no-console': ['warn', { allow: ['warn', 'error'] }],
      eqeqeq: ['error', 'always', { null: 'ignore' }],
    },
  },

  // ── React: chỉ áp cho file có JSX ───────────────────────────────────────────
  {
    files: ['src/**/*.{ts,tsx}'],
    // `configs['recommended-latest']` là bản eslintrc (khai `plugins` bằng mảng string)
    // và ESLint 10 từ chối nó. Bản flat config nằm dưới `configs.flat`.
    extends: [reactHooks.configs.flat['recommended-latest'], reactRefresh.configs.vite],
  },

  // ── File cấu hình chạy ở Node ───────────────────────────────────────────────
  {
    files: ['vite.config.ts', 'playwright.config.ts', 'e2e/**/*.ts'],
    languageOptions: { globals: globals.node },
    rules: {
      'no-console': 'off',
      'react-refresh/only-export-components': 'off',
    },
  },

  // ── File .js (chính là file này) không có project TS nên tắt rule type-checked ──
  {
    files: ['**/*.{js,mjs,cjs}'],
    extends: [tseslint.configs.disableTypeChecked],
    languageOptions: { globals: globals.node },
  },
);
