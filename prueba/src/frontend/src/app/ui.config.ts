import { EnvironmentProviders, Provider } from '@angular/core';
import { provideNzConfig } from 'ng-zorro-antd/core/config';
import { en_GB, provideNzI18n } from 'ng-zorro-antd/i18n';
import { provideNzIcons } from 'ng-zorro-antd/icon';
import { APP_ICONS } from './icons';

/** NG-ZORRO setup shared by the app and the unit tests. */
export function provideUi(): (Provider | EnvironmentProviders)[] {
  return [
    provideNzI18n(en_GB),
    provideNzIcons(APP_ICONS),
    provideNzConfig({ message: { nzTop: 72 } }),
  ];
}
