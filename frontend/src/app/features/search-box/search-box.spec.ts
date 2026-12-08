import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { DatapadStore } from '../../core/datapad.store';
import { SearchBox } from './search-box';

describe('SearchBox', () => {
  const store = { query: signal(''), setQuery: vi.fn() };

  async function render(): Promise<HTMLInputElement> {
    TestBed.configureTestingModule({
      imports: [SearchBox],
      providers: [{ provide: DatapadStore, useValue: store }],
    });
    const fixture = TestBed.createComponent(SearchBox);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).querySelector('input')!;
  }

  beforeEach(() => {
    store.query.set('');
    store.setQuery.mockClear();
  });

  it('renders an accessible search input', async () => {
    const input = await render();

    expect(input).not.toBeNull();
    expect(input.type).toBe('search');
    expect(input.placeholder).toBe('Search characters');
    expect(input.getAttribute('aria-label')).toBe('Search characters');
  });

  it('calls setQuery with what the user types', async () => {
    const input = await render();

    input.value = 'luke';
    input.dispatchEvent(new Event('input'));

    expect(store.setQuery).toHaveBeenCalledWith('luke');
  });

  it('shows the current query', async () => {
    store.query.set('leia');

    const input = await render();

    expect(input.value).toBe('leia');
  });
});
