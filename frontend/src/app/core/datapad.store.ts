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
import { CharacterSummary } from './models';

export interface CharactersState {
  status: 'loading' | 'loaded' | 'error';
  items: CharacterSummary[];
  errorMessage?: string;
}

const SEARCH_DEBOUNCE_MS = 300;

const LOADING: CharactersState = { status: 'loading', items: [] };

/** The single place for UI state: the search query, the character list and the selection. */
@Injectable({ providedIn: 'root' })
export class DatapadStore {
  private readonly api = inject(CharacterApiService);

  private readonly _query = signal('');
  private readonly _characters = signal<CharactersState>(LOADING);
  private readonly _selectedId = signal<number | null>(null);

  readonly query = this._query.asReadonly();
  readonly characters = this._characters.asReadonly();
  readonly selectedId = this._selectedId.asReadonly();

  private readonly queryChanges = new Subject<string>();
  private readonly retries = new Subject<string>();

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
  }

  private load(term: string): Observable<CharactersState> {
    return this.api.search(term).pipe(
      map((items): CharactersState => ({ status: 'loaded', items })),
      // Caught per request, so one failure doesn't end the stream and later searches still run.
      catchError((error: unknown) =>
        of<CharactersState>({ status: 'error', items: [], errorMessage: errorMessageFor(error) }),
      ),
      startWith(LOADING),
    );
  }
}

function errorMessageFor(error: unknown): string {
  return error instanceof HttpErrorResponse && error.status === 502
    ? 'The Star Wars API is unavailable right now. Try again shortly.'
    : 'Something went wrong loading characters.';
}
