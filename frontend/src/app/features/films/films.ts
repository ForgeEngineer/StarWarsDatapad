import { Component, computed, input } from '@angular/core';
import { FilmAppearance } from '../../core/models';
import { toRoman } from '../../shared/to-roman';

/** The FILMS panel: every film in episode order, dimming the ones the character is not in. */
@Component({
  selector: 'app-films',
  templateUrl: './films.html',
  styleUrl: './films.scss',
})
export class Films {
  readonly films = input.required<FilmAppearance[]>();
  /** SWAPI failed to load the films. */
  readonly unavailable = input(false);

  protected readonly ordered = computed(() =>
    [...this.films()]
      .sort((a, b) => a.episodeId - b.episodeId)
      .map((film) => ({ ...film, episode: `Episode ${toRoman(film.episodeId)}` })),
  );
}
