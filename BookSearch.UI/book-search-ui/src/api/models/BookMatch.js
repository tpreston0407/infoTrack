/**
 * Represents a single book match result
 */
export class BookMatch {
  constructor(data = {}) {
    this.rank = data.rank || 0;
    this.title = data.title || '';
    this.author = data.author || '';
    this.firstPublishYear = data.firstPublishYear || null;
    this.openLibraryWorkId = data.openLibraryWorkId || '';
    this.openLibraryAuthorId = data.openLibraryAuthorId || null;
    this.openLibraryUrl = data.openLibraryUrl || '';
    this.coverImageUrl = data.coverImageUrl || null;
    this.explanation = data.explanation || '';
  }

  /**
   * Creates a BookMatch from API response data
   */
  static fromApiResponse(data) {
    return new BookMatch(data);
  }

  /**
   * Creates an array of BookMatch objects from API response array
   */
  static fromApiResponseArray(dataArray) {
    return dataArray.map(data => BookMatch.fromApiResponse(data));
  }
}
