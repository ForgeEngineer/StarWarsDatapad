import { InjectionToken } from '@angular/core';

/** Base path for all backend calls. Relative so `ng serve` proxies it (see proxy.conf.json). */
export const API_BASE_PATH = new InjectionToken<string>('API_BASE_PATH', {
  providedIn: 'root',
  factory: () => '/api',
});
