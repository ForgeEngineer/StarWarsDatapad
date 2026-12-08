import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FilmAppearance } from '../../core/models';
import { Films } from './films';

const NEW_HOPE: FilmAppearance = {
  title: 'A New Hope',
  episodeId: 4,
  releaseDate: '1977-05-25',
  appearsIn: true,
};
const PHANTOM_MENACE: FilmAppearance = {
  title: 'The Phantom Menace',
  episodeId: 1,
  releaseDate: '1999-05-19',
  appearsIn: false,
};
const RETURN_OF_THE_JEDI: FilmAppearance = {
  title: 'Return of the Jedi',
  episodeId: 6,
  releaseDate: '1983-05-25',
  appearsIn: true,
};

describe('Films', () => {
  let fixture: ComponentFixture<Films>;

  function el(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function items(): HTMLElement[] {
    return Array.from(el().querySelectorAll<HTMLElement>('li'));
  }

  async function render(films: FilmAppearance[], unavailable = false): Promise<void> {
    TestBed.configureTestingModule({ imports: [Films] });
    fixture = TestBed.createComponent(Films);
    fixture.componentRef.setInput('films', films);
    fixture.componentRef.setInput('unavailable', unavailable);
    await fixture.whenStable();
  }

  it('has a FILMS heading', async () => {
    await render([NEW_HOPE]);

    expect(el().querySelector('h3')?.textContent?.trim()).toBe('FILMS');
  });

  it('lists the films in episode order with their episode numeral', async () => {
    await render([RETURN_OF_THE_JEDI, NEW_HOPE, PHANTOM_MENACE]);

    expect(items().map((li) => li.querySelector('.film-title')?.textContent?.trim())).toEqual([
      'The Phantom Menace',
      'A New Hope',
      'Return of the Jedi',
    ]);
    expect(items().map((li) => li.querySelector('.episode')?.textContent?.trim())).toEqual([
      'Episode I',
      'Episode IV',
      'Episode VI',
    ]);
  });

  it('gives each film a decorative image placeholder', async () => {
    await render([NEW_HOPE]);

    expect(items()[0].querySelector('.poster')?.getAttribute('aria-hidden')).toBe('true');
  });

  it('dims films the character does not appear in and says so to screen readers', async () => {
    await render([PHANTOM_MENACE, NEW_HOPE]);

    const [absent, present] = items();
    expect(absent.classList).toContain('absent');
    expect(absent.querySelector('.visually-hidden')?.textContent?.trim()).toBe(
      '(character does not appear)',
    );
    expect(present.classList).not.toContain('absent');
    expect(present.querySelector('.visually-hidden')).toBeNull();
  });

  it('says the films could not be loaded when SWAPI failed', async () => {
    await render([], true);

    expect(el().textContent).toContain("Couldn't load films.");
    expect(el().querySelector('ul')).toBeNull();
  });

  it('says there are no films when the list is empty', async () => {
    await render([]);

    expect(el().textContent).toContain('No films.');
    expect(el().textContent).not.toContain("Couldn't load");
    expect(el().querySelector('ul')).toBeNull();
  });
});
