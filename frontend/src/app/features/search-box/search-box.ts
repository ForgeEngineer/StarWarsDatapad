import { Component, inject } from '@angular/core';
import { DatapadStore } from '../../core/datapad.store';

/** The header search input. Every keystroke goes to the store, which debounces the request. */
@Component({
  selector: 'app-search-box',
  templateUrl: './search-box.html',
  styleUrl: './search-box.scss',
})
export class SearchBox {
  protected readonly store = inject(DatapadStore);

  protected onInput(event: Event): void {
    this.store.setQuery((event.target as HTMLInputElement).value);
  }
}
