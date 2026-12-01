import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import tseslint from 'typescript-eslint'

/**
 * Pages and partials in `src/modules` only compose components: no `className`, no `style`, no raw HTML element. All styling
 * lives in `src/app/components` (frontend-standards rule F-6).
 */
const RAW_HTML =
  'div|span|p|h1|h2|h3|h4|h5|h6|ul|ol|li|dl|dt|dd|table|thead|tbody|tfoot|tr|td|th|section|aside|nav|header|footer|main|article|strong|em|small|b|i|form|label|a|img|button|hr|br|input|select|textarea|blockquote|pre|code'

const moduleMarkupRule = {
  files: ['src/modules/**/*.tsx'],
  rules: {
    'no-restricted-syntax': [
      'error',
      {
        selector: 'JSXAttribute[name.name=/^(className|style)$|ClassName$/]',
        message: 'Pages compose components only: style through a component prop, not className or style (frontend-standards F-6).',
      },
      {
        selector: `JSXOpeningElement[name.name=/^(${RAW_HTML})$/]`,
        message: 'Pages compose components only: use a component from src/app/components instead of a raw HTML element (frontend-standards F-6).',
      },
    ],
  },
}

export default tseslint.config(
  { ignores: ['dist', 'node_modules', '.unported-formControls'] },
  {
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    files: ['**/*.{ts,tsx}'],
    languageOptions: { ecmaVersion: 2022, globals: globals.browser },
    linterOptions: { reportUnusedDisableDirectives: 'error' },
    plugins: { 'react-hooks': reactHooks },
    // Every rule is an error: the project keeps zero warnings.
    rules: {
      'react-hooks/rules-of-hooks': 'error',
      'react-hooks/exhaustive-deps': 'error',
      '@typescript-eslint/no-explicit-any': 'error',
      '@typescript-eslint/consistent-type-imports': 'error',
    },
  },
  moduleMarkupRule,
)
