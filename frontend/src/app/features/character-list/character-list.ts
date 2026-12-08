import { Component, ElementRef, afterRenderEffect, computed, inject } from '@angular/core';
import { DatapadStore } from '../../core/datapad.store';

/** The CHARACTERS panel: loading, error, empty and loaded states of the search results. */
@Component({
  selector: 'app-character-list',
  templateUrl: './character-list.html',
  styleUrl: './character-list.scss',
})
export class CharacterList {
  protected readonly store = inject(DatapadStore);
  private readonly host: ElementRef<HTMLElement> = inject(ElementRef);

  protected readonly term = computed(() => this.store.query().trim());

  constructor() {
    // The list scrolls internally on desktop: when the selection changes, bring it into view if it is outside.
    afterRenderEffect(() => {
      if (this.store.selectedId() === null) return;
      this.revealSelected();
    });
  }

  private revealSelected(): void {
    const list = this.host.nativeElement.querySelector<HTMLElement>('ul.character-list');
    const selected = list?.querySelector<HTMLElement>('.character.selected');
    if (!list || !selected) return;

    const view = list.getBoundingClientRect();
    const item = selected.getBoundingClientRect();
    if (item.top < view.top || item.bottom > view.bottom) {
      selected.scrollIntoView({ block: 'nearest' });
    }
  }
}
