import { Component, computed, input } from '@angular/core';
import { CraftInfo } from '../../core/models';
import { formatValue } from '../../shared/format-value';

let nextId = 0;

/** A panel of starships or vehicles: the same layout for both, named by `title`. */
@Component({
  selector: 'app-craft-list',
  templateUrl: './craft-list.html',
  styleUrl: './craft-list.scss',
})
export class CraftList {
  /** The panel heading, e.g. "STARSHIPS"; its lowercase form names the craft in messages. */
  readonly title = input.required<string>();
  readonly items = input.required<CraftInfo[]>();
  /** SWAPI failed to load these craft. */
  readonly unavailable = input(false);

  protected readonly headingId = `craft-list-${nextId++}-title`;
  protected readonly noun = computed(() => this.title().toLowerCase());

  protected readonly rows = computed(() =>
    this.items().map((craft) => ({
      name: craft.name,
      class: formatValue(craft.class),
      crew: `${formatValue(craft.crew)} / ${formatValue(craft.passengers)}`,
      model: `${formatValue(craft.model)} / ${formatValue(craft.manufacturer)}`,
    })),
  );
}
