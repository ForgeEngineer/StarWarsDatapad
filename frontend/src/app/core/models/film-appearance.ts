/** A film, with whether the character appears in it (the API returns every film). */
export interface FilmAppearance {
  title: string;
  episodeId: number;
  releaseDate: string | null;
  appearsIn: boolean;
}
