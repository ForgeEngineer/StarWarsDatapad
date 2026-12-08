import { Component } from '@angular/core';
import { CharacterDetailsComponent } from './features/character-details/character-details';
import { CharacterList } from './features/character-list/character-list';
import { SearchBox } from './features/search-box/search-box';

@Component({
  selector: 'app-root',
  imports: [CharacterDetailsComponent, CharacterList, SearchBox],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {}
