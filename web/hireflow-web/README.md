# HireFlow web app

- This folder holds the Angular 22 app for HireFlow.
- The app talks to the API through the YARP gateway.

## Run it

```bash
npm ci
npx ng serve
```

- Open http://localhost:4200.
- The app reloads when you save a file.

## Test and build

```bash
npx ng test --watch=false --browsers=ChromeHeadless
npx ng build
```

- The build writes to `dist/hireflow-web`.

## Learn more

- Angular docs: https://angular.dev
- Coding rules: `../../CONTRIBUTING.md`
