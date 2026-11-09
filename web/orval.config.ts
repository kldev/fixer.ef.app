import { defineConfig } from 'orval';

// Angular HttpClient services from the API's OpenAPI document, one file per tag.
// Regenerate with `npm run api:gen` (builds the document first); do not edit the output by hand.
export default defineConfig({
  kFixer: {
    input: {
      target: './openapi/k-fixer-api.json',
    },
    output: {
      client: 'angular',
      mode: 'tags-split',
      target: './src/app/api/k-fixer.ts',
      schemas: './src/app/api/model',
      clean: true,
      prettier: true,
      override: {
        angular: {
          provideIn: 'root',
          retrievalClient: 'httpClient',
        },
      },
    },
  },
});
