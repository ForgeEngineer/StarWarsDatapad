import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  let fixture: ComponentFixture<App>;
  let el: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    el = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('should render the datapad header with the search box', () => {
    // The store loads every character on start.
    TestBed.inject(HttpTestingController).expectOne('/api/characters').flush([]);

    expect(el.querySelector('header h1')?.textContent).toContain('Star Wars Character Datapad');
    expect(el.querySelector('header app-search-box input')).not.toBeNull();
  });

  it('should render the character list panel and the details placeholder', async () => {
    TestBed.inject(HttpTestingController)
      .expectOne('/api/characters')
      .flush([{ id: 1, name: 'Luke Skywalker' }]);
    await fixture.whenStable();

    expect(el.querySelector('main app-character-list')?.textContent).toContain('Luke Skywalker');
    expect(el.querySelector('main .details-placeholder')?.textContent).toContain(
      'Select a character to view details',
    );
  });
});
