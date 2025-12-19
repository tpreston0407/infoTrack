/**
 * Represents a book search request
 */
export class BookSearchRequest {
  constructor(query) {
    this.query = query || '';
  }

  /**
   * Converts the request to JSON for API submission
   */
  toJSON() {
    return {
      query: this.query
    };
  }

  /**
   * Validates the request
   */
  isValid() {
    return this.query && this.query.trim().length > 0;
  }
}
