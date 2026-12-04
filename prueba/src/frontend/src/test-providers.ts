import { provideUi } from './app/ui.config';

// Applied to every unit test (angular.json → test.providersFile) so NG-ZORRO components render
// with their icons registered and never try to fetch SVGs over HTTP.
const testProviders = [...provideUi()];

export default testProviders;
