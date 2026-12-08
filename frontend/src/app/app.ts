import { Component } from '@angular/core';
import { CharacterList } from './features/character-list/character-list';
import { SearchBox } from './features/search-box/search-box';

@Component({
  selector: 'app-root',
  imports: [CharacterList, SearchBox],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {}
