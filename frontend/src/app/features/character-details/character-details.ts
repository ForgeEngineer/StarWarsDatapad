import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { DatapadStore } from '../../core/datapad.store';
import { CharacterAttributes, CharacterSection, PlanetInfo, SpeciesInfo } from '../../core/models';
import { formatValue } from '../../shared/format-value';
import { CraftList } from '../craft-list/craft-list';
import { Films } from '../films/films';

/** One label/value line of a details table. */
interface Row {
  label: string;
  value: string;
}

const ASSUMED_SPECIES_NOTE =
  'SWAPI does not list a species for this character; humans are unlisted by convention';

/**
 * The details panel: the selected character's attributes, species and homeworld, then the
 * films, starships and vehicles sections below it once the details have loaded.
 */
@Component({
  selector: 'app-character-details',
  imports: [CraftList, Films, NgTemplateOutlet],
  templateUrl: './character-details.html',
  styleUrl: './character-details.scss',
})
export class CharacterDetailsComponent {
  protected readonly store = inject(DatapadStore);

  protected readonly assumedSpeciesNote = ASSUMED_SPECIES_NOTE;

  private readonly data = computed(() => this.store.details().data);

  protected readonly attributeRows = computed(() => {
    const attributes = this.data()?.attributes;
    return attributes ? attributeRows(attributes) : [];
  });

  protected readonly speciesRows = computed(() => {
    const species = this.data()?.species;
    return species ? speciesRows(species) : [];
  });

  protected readonly homeworldRows = computed(() => {
    const homeworld = this.data()?.homeworld;
    return homeworld ? homeworldRows(homeworld) : [];
  });

  /** Whether SWAPI failed to load a section (as opposed to the character not having one). */
  protected isUnavailable(section: CharacterSection): boolean {
    return this.data()?.unavailableSections.includes(section) ?? false;
  }
}

function attributeRows(a: CharacterAttributes): Row[] {
  return [
    { label: 'Birth year', value: formatValue(a.birthYear) },
    { label: 'Gender', value: formatValue(a.gender) },
    { label: 'Height', value: formatValue(a.height, 'cm') },
    { label: 'Mass', value: formatValue(a.mass, 'kg') },
    { label: 'Eye color', value: formatValue(a.eyeColor) },
    { label: 'Hair color', value: formatValue(a.hairColor) },
    { label: 'Skin color', value: formatValue(a.skinColor) },
  ];
}

function speciesRows(s: SpeciesInfo): Row[] {
  return [
    { label: 'Classification', value: formatValue(s.classification) },
    { label: 'Designation', value: formatValue(s.designation) },
    { label: 'Average height', value: formatValue(s.averageHeight, 'cm') },
    { label: 'Average lifespan', value: formatValue(s.averageLifespan, 'yr') },
    { label: 'Language', value: formatValue(s.language) },
  ];
}

function homeworldRows(p: PlanetInfo): Row[] {
  return [
    { label: 'Population', value: formatValue(p.population) },
    { label: 'Terrain', value: formatValue(p.terrain) },
    { label: 'Climate', value: formatValue(p.climate) },
    { label: 'Surface water', value: formatValue(p.surfaceWater, '%') },
    { label: 'Diameter', value: formatValue(p.diameter, 'km') },
    { label: 'Rotation period', value: formatValue(p.rotationPeriod, 'hr') },
    { label: 'Orbital period', value: formatValue(p.orbitalPeriod, 'd') },
    { label: 'Gravity', value: formatValue(p.gravity) },
  ];
}
