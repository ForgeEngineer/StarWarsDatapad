import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  Observable,
  Subject,
  catchError,
  debounceTime,
  distinctUntilChanged,
  map,
  merge,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { CharacterApiService } from './character-api.service';
import { CharacterDetails, CharacterSummary } from './models';

export interface CharactersState {
  status: 'loading' | 'loaded' | 'error';
  items: CharacterSummary[];
  errorMessage?: string;
}

export interface DetailsState {
  status: 'idle' | 'loading' | 'loaded' | 'notFound' | 'error';
  data?: CharacterDetails;
  errorMessage?: string;
}

const SEARCH_DEBOUNCE_MS = 300;

const LOADING: CharactersState = { status: 'loading', items: [] };

/** The single place for UI state: the search query, the character list, the selection and its details. */
@Injectable({ providedIn: 'root' })
export class DatapadStore {
  private readonly api = inject(CharacterApiService);

  private readonly _query = signal('');
  private readonly _characters = signal<CharactersState>(LOADING);
  private readonly _selectedId = signal<number | null>(null);
  private readonly _details = signal<DetailsState>({ status: 'idle' });

  readonly query = this._query.asReadonly();
  readonly characters = this._characters.asReadonly();
  readonly selectedId = this._selectedId.asReadonly();
  readonly details = this._details.asReadonly();

  private readonly queryChanges = new Subject<string>();
  private readonly retries = new Subject<string>();
  private readonly detailRequests = new Subject<number>();

  constructor() {
    // Typing is debounced and de-duplicated (on the trimmed term); the initial '' loads everyone.
    const typed = this.queryChanges.pipe(
      debounceTime(SEARCH_DEBOUNCE_MS),
      map((query) => query.trim()),
      startWith(''),
      distinctUntilChanged(),
    );

    // A retry bypasses the debounce and the de-duplication. switchMap: the latest request wins.
    merge(typed, this.retries)
      .pipe(
        switchMap((term) => this.load(term)),
        takeUntilDestroyed(),
      )
      .subscribe((state) => this._characters.set(state));

    // Selections and detail retries share one stream, so switchMap lets the latest one win.
    this.detailRequests
      .pipe(
        switchMap((id) => this.loadDetails(id)),
        takeUntilDestroyed(),
      )
      .subscribe((state) => this._details.set(state));
  }

  setQuery(query: string): void {
    this._query.set(query);
    this.queryChanges.next(query);
  }

  retry(): void {
    this.retries.next(this._query().trim());
  }

  select(id: number): void {
    this._selectedId.set(id);
    this.detailRequests.next(id);
  }

  retryDetails(): void {
    const id = this._selectedId();
    if (id !== null) {
      this.detailRequests.next(id);
    }
  }

  private load(term: string): Observable<CharactersState> {
    return this.api.search(term).pipe(
      map((items): CharactersState => ({ status: 'loaded', items })),
      // Caught per request, so one failure doesn't end the stream and later searches still run.
      catchError((error: unknown) =>
        of<CharactersState>({
          status: 'error',
          items: [],
          errorMessage: errorMessageFor(error, 'Something went wrong loading characters.'),
        }),
      ),
      startWith(LOADING),
    );
  }

  private loadDetails(id: number): Observable<DetailsState> {
    return this.api.getDetails(id).pipe(
      map((data): DetailsState => ({ status: 'loaded', data })),
      catchError((error: unknown) =>
        of<DetailsState>(
          error instanceof HttpErrorResponse && error.status === 404
            ? { status: 'notFound' }
            : {
                status: 'error',
                errorMessage: errorMessageFor(
                  error,
                  'Something went wrong loading this character.',
                ),
              },
        ),
      ),
      startWith<DetailsState>({ status: 'loading' }),
    );
  }
}

function errorMessageFor(error: unknown, fallback: string): string {
  return error instanceof HttpErrorResponse && error.status === 502
    ? 'The Star Wars API is unavailable right now. Try again shortly.'
    : fallback;
}
