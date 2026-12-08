import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Observable, Subject, of, throwError } from 'rxjs';
import { CharacterApiService } from './character-api.service';
import { DatapadStore } from './datapad.store';
import { CharacterDetails, CharacterSummary } from './models';
import { lukeDetails } from '../testing/character-details.fixture';

const LUKE: CharacterSummary = { id: 1, name: 'Luke Skywalker' };
const LEIA: CharacterSummary = { id: 5, name: 'Leia Organa' };

describe('DatapadStore', () => {
  let search: ReturnType<typeof vi.fn<(query: string) => Observable<CharacterSummary[]>>>;
  let getDetails: ReturnType<typeof vi.fn<(id: number) => Observable<CharacterDetails>>>;

  function createStore(): DatapadStore {
    TestBed.configureTestingModule({
      providers: [{ provide: CharacterApiService, useValue: { search, getDetails } }],
    });
    return TestBed.inject(DatapadStore);
  }

  function searchedQueries(): string[] {
    return search.mock.calls.map(([query]) => query);
  }

  beforeEach(() => {
    vi.useFakeTimers();
    search = vi.fn((_query: string) => of([LUKE, LEIA]));
    getDetails = vi.fn((id: number) => of(lukeDetails({ id })));
  });

  afterEach(() => vi.useRealTimers());

  it('loads every character on init: loading, then loaded', () => {
    const response = new Subject<CharacterSummary[]>();
    search.mockReturnValue(response);

    const store = createStore();

    expect(searchedQueries()).toEqual(['']);
    expect(store.characters().status).toBe('loading');

    response.next([LUKE, LEIA]);

    expect(store.characters()).toEqual({ status: 'loaded', items: [LUKE, LEIA] });
  });

  it('setQuery updates the query signal immediately', () => {
    const store = createStore();

    store.setQuery('lu');

    expect(store.query()).toBe('lu');
  });

  it('debounces query changes: only the last one is requested, 300 ms after it', () => {
    const store = createStore();
    search.mockClear();

    store.setQuery('l');
    vi.advanceTimersByTime(100);
    store.setQuery('lu');
    vi.advanceTimersByTime(100);
    store.setQuery('luke');
    vi.advanceTimersByTime(299);

    expect(searchedQueries()).toEqual([]);

    vi.advanceTimersByTime(1);

    expect(searchedQueries()).toEqual(['luke']);
  });

  it('does not re-request a query equal to the last one (after trimming)', () => {
    const store = createStore();
    store.setQuery('luke');
    vi.advanceTimersByTime(300);
    search.mockClear();

    store.setQuery('luke ');
    vi.advanceTimersByTime(300);

    expect(searchedQueries()).toEqual([]);
  });

  it('shows loading while a search is in flight', () => {
    const store = createStore();
    search.mockReturnValue(new Subject<CharacterSummary[]>());

    store.setQuery('luke');
    vi.advanceTimersByTime(300);

    expect(store.characters().status).toBe('loading');
  });

  it('keeps only the latest response when an older request answers late', () => {
    const slow = new Subject<CharacterSummary[]>();
    const fast = new Subject<CharacterSummary[]>();
    const store = createStore();
    search.mockReturnValueOnce(slow).mockReturnValueOnce(fast);

    store.setQuery('le');
    vi.advanceTimersByTime(300);
    store.setQuery('luke');
    vi.advanceTimersByTime(300);
    fast.next([LUKE]);
    slow.next([LEIA]);

    expect(store.characters()).toEqual({ status: 'loaded', items: [LUKE] });
  });

  it('reports a 502 as the Star Wars API being unavailable', () => {
    search.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 502 })));

    const store = createStore();

    expect(store.characters()).toEqual({
      status: 'error',
      items: [],
      errorMessage: 'The Star Wars API is unavailable right now. Try again shortly.',
    });
  });

  it.each([0, 500, 404])('reports any other failure (%i) with a generic message', (status) => {
    search.mockReturnValue(throwError(() => new HttpErrorResponse({ status })));

    const store = createStore();

    expect(store.characters().status).toBe('error');
    expect(store.characters().errorMessage).toBe('Something went wrong loading characters.');
  });

  it('keeps searching after an error', () => {
    search.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 502 })));
    const store = createStore();

    store.setQuery('luke');
    vi.advanceTimersByTime(300);

    expect(store.characters()).toEqual({ status: 'loaded', items: [LUKE, LEIA] });
  });

  it('retry re-requests the current query right away', () => {
    const store = createStore();
    store.setQuery(' luke ');
    vi.advanceTimersByTime(300);
    search.mockClear();
    search.mockReturnValue(of([LUKE]));

    store.retry();

    expect(searchedQueries()).toEqual(['luke']);
    expect(store.characters()).toEqual({ status: 'loaded', items: [LUKE] });
  });

  it('retry after a failed initial load re-requests everyone', () => {
    search.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 502 })));
    const store = createStore();

    store.retry();

    expect(searchedQueries()).toEqual(['', '']);
    expect(store.characters().status).toBe('loaded');
  });

  it('select sets selectedId', () => {
    const store = createStore();

    expect(store.selectedId()).toBeNull();

    store.select(5);

    expect(store.selectedId()).toBe(5);
  });

  describe('details', () => {
    function requestedIds(): number[] {
      return getDetails.mock.calls.map(([id]) => id);
    }

    it('is idle before anything is selected', () => {
      const store = createStore();

      expect(store.details()).toEqual({ status: 'idle' });
      expect(getDetails).not.toHaveBeenCalled();
    });

    it('select loads the details: loading, then loaded', () => {
      const response = new Subject<CharacterDetails>();
      getDetails.mockReturnValue(response);
      const store = createStore();

      store.select(1);

      expect(requestedIds()).toEqual([1]);
      expect(store.details()).toEqual({ status: 'loading' });

      response.next(lukeDetails());

      expect(store.details()).toEqual({ status: 'loaded', data: lukeDetails() });
    });

    it('keeps only the latest selection when an older request answers late', () => {
      const slow = new Subject<CharacterDetails>();
      const fast = new Subject<CharacterDetails>();
      getDetails.mockReturnValueOnce(slow).mockReturnValueOnce(fast);
      const store = createStore();

      store.select(1);
      store.select(5);
      fast.next(lukeDetails({ id: 5, name: 'Leia Organa' }));
      slow.next(lukeDetails());

      expect(store.selectedId()).toBe(5);
      expect(store.details()).toEqual({
        status: 'loaded',
        data: lukeDetails({ id: 5, name: 'Leia Organa' }),
      });
    });

    it('reports a 404 as not found', () => {
      getDetails.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
      const store = createStore();

      store.select(999);

      expect(store.details()).toEqual({ status: 'notFound' });
    });

    it('reports a 502 as the Star Wars API being unavailable', () => {
      getDetails.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 502 })));
      const store = createStore();

      store.select(1);

      expect(store.details()).toEqual({
        status: 'error',
        errorMessage: 'The Star Wars API is unavailable right now. Try again shortly.',
      });
    });

    it.each([0, 500])('reports any other failure (%i) with a generic message', (status) => {
      getDetails.mockReturnValue(throwError(() => new HttpErrorResponse({ status })));
      const store = createStore();

      store.select(1);

      expect(store.details()).toEqual({
        status: 'error',
        errorMessage: 'Something went wrong loading this character.',
      });
    });

    it('keeps loading selections after an error', () => {
      getDetails.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 502 })));
      const store = createStore();

      store.select(1);
      store.select(5);

      expect(store.details()).toEqual({ status: 'loaded', data: lukeDetails({ id: 5 }) });
    });

    it('retryDetails re-requests the selected character', () => {
      getDetails.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 502 })));
      const store = createStore();
      store.select(5);

      store.retryDetails();

      expect(requestedIds()).toEqual([5, 5]);
      expect(store.details()).toEqual({ status: 'loaded', data: lukeDetails({ id: 5 }) });
    });

    it('retryDetails does nothing when nothing is selected', () => {
      const store = createStore();

      store.retryDetails();

      expect(getDetails).not.toHaveBeenCalled();
      expect(store.details()).toEqual({ status: 'idle' });
    });
  });
});
