import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CraftInfo } from '../../core/models';
import { CraftList } from './craft-list';

const X_WING: CraftInfo = {
  name: 'X-wing',
  class: 'Starfighter',
  model: 'T-65 X-wing',
  manufacturer: 'Incom Corporation',
  crew: '1',
  passengers: '0',
};
const IMPERIAL_SHUTTLE: CraftInfo = {
  name: 'Imperial shuttle',
  class: 'Armed government transport',
  model: 'Lambda-class T-4a shuttle',
  manufacturer: 'Sienar Fleet Systems',
  crew: '6',
  passengers: '20',
};

describe('CraftList', () => {
  let fixture: ComponentFixture<CraftList>;

  function el(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function items(): HTMLElement[] {
    return Array.from(el().querySelectorAll<HTMLElement>('li'));
  }

  function text(item: HTMLElement, selector: string): string | undefined {
    return item.querySelector(selector)?.textContent?.trim();
  }

  async function render(title: string, items: CraftInfo[], unavailable = false): Promise<void> {
    TestBed.configureTestingModule({ imports: [CraftList] });
    fixture = TestBed.createComponent(CraftList);
    fixture.componentRef.setInput('title', title);
    fixture.componentRef.setInput('items', items);
    fixture.componentRef.setInput('unavailable', unavailable);
    await fixture.whenStable();
  }

  it('is a section labelled by its title', async () => {
    await render('STARSHIPS', [X_WING]);

    const section = el().querySelector('section')!;
    const heading = el().querySelector('h3')!;
    expect(heading.textContent?.trim()).toBe('STARSHIPS');
    expect(section.getAttribute('aria-labelledby')).toBe(heading.id);
    expect(heading.id).not.toBe('');
  });

  it('gives each instance its own heading id', async () => {
    await render('STARSHIPS', [X_WING]);
    const first = el().querySelector('h3')!.id;

    fixture = TestBed.createComponent(CraftList);
    fixture.componentRef.setInput('title', 'VEHICLES');
    fixture.componentRef.setInput('items', []);
    await fixture.whenStable();

    expect(el().querySelector('h3')!.id).not.toBe(first);
  });

  it('shows each craft with a placeholder, name, class, crew/passengers and model/manufacturer', async () => {
    await render('STARSHIPS', [X_WING, IMPERIAL_SHUTTLE]);

    expect(items()).toHaveLength(2);
    const [xWing] = items();
    expect(xWing.querySelector('.thumbnail')?.getAttribute('aria-hidden')).toBe('true');
    expect(text(xWing, '.craft-name')).toBe('X-wing');
    expect(text(xWing, '.craft-class')).toBe('Starfighter');
    expect(text(xWing, '.crew')).toBe('Crew / Passengers: 1 / 0');
    expect(text(xWing, '.model')).toBe('Model / Manufacturer: T-65 X-wing / Incom Corporation');
    expect(text(items()[1], '.craft-name')).toBe('Imperial shuttle');
  });

  it('shows missing values as "Unknown" and groups large numbers', async () => {
    await render('STARSHIPS', [
      { ...X_WING, class: null, crew: '342953', passengers: null, manufacturer: null },
    ]);

    const [craft] = items();
    expect(text(craft, '.craft-class')).toBe('Unknown');
    expect(text(craft, '.crew')).toBe('Crew / Passengers: 342,953 / Unknown');
    expect(text(craft, '.model')).toBe('Model / Manufacturer: T-65 X-wing / Unknown');
  });

  it.each([
    ['STARSHIPS', 'No starships.'],
    ['VEHICLES', 'No vehicles.'],
  ])('says there are none for %s when the list is empty', async (title, message) => {
    await render(title, []);

    expect(el().textContent).toContain(message);
    expect(el().querySelector('ul')).toBeNull();
  });

  it.each([
    ['STARSHIPS', "Couldn't load starships."],
    ['VEHICLES', "Couldn't load vehicles."],
  ])('says %s could not be loaded when SWAPI failed', async (title, message) => {
    await render(title, [], true);

    expect(el().textContent).toContain(message);
    expect(el().textContent).not.toContain('No ');
    expect(el().querySelector('ul')).toBeNull();
  });
});
