import { BookMatch } from './BookMatch';
import { QueryInfo } from './QueryInfo';

/**
 * Represents a book search response from the API
 */
export class BookSearchResponse {
  constructor(data = {}) {
    this.success = data.success || false;
    this.matches = data.matches ? BookMatch.fromApiResponseArray(data.matches) : [];
    this.queryInfo = data.queryInfo ? QueryInfo.fromApiResponse(data.queryInfo) : null;
    this.errorMessage = data.errorMessage || null;
  }

  /**
   * Creates a BookSearchResponse from API response data
   */
  static fromApiResponse(data) {
    return new BookSearchResponse(data);
  }

  /**
   * Checks if the search was successful
   */
  isSuccessful() {
    return this.success;
  }

  /**
   * Checks if there are any matches
   */
  hasMatches() {
    return this.matches && this.matches.length > 0;
  }

  /**
   * Gets the number of matches
   */
  getMatchCount() {
    return this.matches ? this.matches.length : 0;
  }
}
