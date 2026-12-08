import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CharacterApiService } from './character-api.service';
import { CharacterDetails, CharacterSummary } from './models';

describe('CharacterApiService', () => {
  let service: CharacterApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CharacterApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  describe('search', () => {
    it.each(['', '   '])('sends no search param for a blank query (%j)', (query) => {
      let result: CharacterSummary[] | undefined;
      service.search(query).subscribe((r) => (result = r));

      const req = http.expectOne('/api/characters');
      expect(req.request.method).toBe('GET');
      expect(req.request.params.has('search')).toBe(false);
      req.flush([{ id: 1, name: 'Luke Skywalker' }]);

      expect(result).toEqual([{ id: 1, name: 'Luke Skywalker' }]);
    });

    it('sends the trimmed query as the search param', () => {
      service.search('  luke  ').subscribe();

      const req = http.expectOne('/api/characters?search=luke');
      expect(req.request.params.get('search')).toBe('luke');
      req.flush([]);
    });

    it('URL-encodes the search param', () => {
      service.search('Padmé & co').subscribe();

      http.expectOne('/api/characters?search=Padm%C3%A9%20%26%20co').flush([]);
    });
  });

  describe('getDetails', () => {
    it('requests /api/characters/{id}', () => {
      let result: CharacterDetails | undefined;
      service.getDetails(42).subscribe((r) => (result = r));

      const req = http.expectOne('/api/characters/42');
      expect(req.request.method).toBe('GET');
      req.flush({ id: 42, name: 'Someone' });

      expect(result?.id).toBe(42);
    });
  });
});
