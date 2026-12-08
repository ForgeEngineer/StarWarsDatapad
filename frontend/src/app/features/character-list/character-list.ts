import { Component, computed, inject } from '@angular/core';
import { DatapadStore } from '../../core/datapad.store';

/** The CHARACTERS panel: loading, error, empty and loaded states of the search results. */
@Component({
  selector: 'app-character-list',
  templateUrl: './character-list.html',
  styleUrl: './character-list.scss',
})
export class CharacterList {
  protected readonly store = inject(DatapadStore);

  protected readonly term = computed(() => this.store.query().trim());
}
