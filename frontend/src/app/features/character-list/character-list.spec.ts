import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CharactersState, DatapadStore } from '../../core/datapad.store';
import { CharacterList } from './character-list';

describe('CharacterList', () => {
  const store = {
    query: signal(''),
    characters: signal<CharactersState>({ status: 'loading', items: [] }),
    selectedId: signal<number | null>(null),
    retry: vi.fn(),
    select: vi.fn(),
  };

  let fixture: ComponentFixture<CharacterList>;

  function el(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  function buttons(): HTMLButtonElement[] {
    return Array.from(el().querySelectorAll<HTMLButtonElement>('li button'));
  }

  async function render(): Promise<void> {
    TestBed.configureTestingModule({
      imports: [CharacterList],
      providers: [{ provide: DatapadStore, useValue: store }],
    });
    fixture = TestBed.createComponent(CharacterList);
    await fixture.whenStable();
  }

  beforeEach(() => {
    store.query.set('');
    store.characters.set({ status: 'loading', items: [] });
    store.selectedId.set(null);
    store.retry.mockClear();
    store.select.mockClear();
  });

  it('has a CHARACTERS heading', async () => {
    await render();

    expect(el().querySelector('h2')?.textContent?.trim()).toBe('CHARACTERS');
  });

  it('shows a loading status while loading', async () => {
    await render();

    const status = el().querySelector('[role="status"]');
    expect(status?.textContent?.trim()).toBe('Loading characters…');
    expect(el().querySelector('ul')).toBeNull();
  });

  describe('on error', () => {
    beforeEach(() =>
      store.characters.set({
        status: 'error',
        items: [],
        errorMessage: 'The Star Wars API is unavailable right now. Try again shortly.',
      }),
    );

    it('shows the error message', async () => {
      await render();

      expect(el().querySelector('[role="alert"]')?.textContent).toContain(
        'The Star Wars API is unavailable right now. Try again shortly.',
      );
    });

    it('retries when Retry is clicked', async () => {
      await render();

      const retry = Array.from(el().querySelectorAll('button')).find(
        (b) => b.textContent?.trim() === 'Retry',
      );
      retry!.click();

      expect(store.retry).toHaveBeenCalledOnce();
    });
  });

  describe('when loaded but empty', () => {
    it('says no characters match the query', async () => {
      store.query.set(' zzz ');
      store.characters.set({ status: 'loaded', items: [] });

      await render();

      expect(el().textContent).toContain('No characters match “zzz”.');
      expect(el().querySelector('ul')).toBeNull();
    });

    it('says no characters were found when there is no query', async () => {
      store.characters.set({ status: 'loaded', items: [] });

      await render();

      expect(el().textContent).toContain('No characters found.');
    });
  });

  describe('when loaded with characters', () => {
    beforeEach(() =>
      store.characters.set({
        status: 'loaded',
        items: [
          { id: 1, name: 'Luke Skywalker' },
          { id: 5, name: 'Leia Organa' },
        ],
      }),
    );

    it('lists each character as a button', async () => {
      await render();

      expect(buttons().map((b) => b.textContent?.trim())).toEqual([
        'Luke Skywalker',
        'Leia Organa',
      ]);
      expect(buttons().every((b) => b.type === 'button')).toBe(true);
    });

    it('selects a character when it is clicked', async () => {
      await render();

      buttons()[1].click();

      expect(store.select).toHaveBeenCalledWith(5);
    });

    it('marks only the selected character as current', async () => {
      store.selectedId.set(5);

      await render();

      expect(buttons().map((b) => b.getAttribute('aria-current'))).toEqual([null, 'true']);
      expect(buttons()[1].classList).toContain('selected');
    });

    it('updates the selection marker when the selection changes', async () => {
      await render();

      store.selectedId.set(1);
      await fixture.whenStable();

      expect(buttons()[0].getAttribute('aria-current')).toBe('true');
    });

    describe('keeping the selection visible', () => {
      // jsdom has no layout: give the scrolling list and the items explicit boxes.
      function box(top: number, bottom: number): DOMRect {
        return { top, bottom, left: 0, right: 200, width: 200, height: bottom - top } as DOMRect;
      }

      function layOut(itemBoxes: [number, number][]): ReturnType<typeof vi.fn>[] {
        const list = el().querySelector<HTMLElement>('ul.character-list')!;
        vi.spyOn(list, 'getBoundingClientRect').mockReturnValue(box(0, 520));
        return buttons().map((button, i) => {
          vi.spyOn(button, 'getBoundingClientRect').mockReturnValue(box(...itemBoxes[i]));
          const scroll = vi.fn();
          button.scrollIntoView = scroll;
          return scroll;
        });
      }

      it('scrolls the newly selected character into view when it is outside the list', async () => {
        await render();
        const [, leiaScroll] = layOut([
          [0, 40],
          [600, 640],
        ]);

        store.selectedId.set(5);
        await fixture.whenStable();

        expect(leiaScroll).toHaveBeenCalledExactlyOnceWith({ block: 'nearest' });
      });

      it('does not scroll when the newly selected character is already visible', async () => {
        await render();
        const scrolls = layOut([
          [0, 40],
          [40, 80],
        ]);

        store.selectedId.set(5);
        await fixture.whenStable();

        scrolls.forEach((scroll) => expect(scroll).not.toHaveBeenCalled());
      });
    });
  });
});
