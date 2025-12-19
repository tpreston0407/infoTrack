/**
 * Represents the AI-extracted query information
 */
export class QueryInfo {
  constructor(data = {}) {
    this.title = data.title || null;
    this.author = data.author || null;
    this.keywords = data.keywords || [];
  }

  /**
   * Creates a QueryInfo from API response data
   */
  static fromApiResponse(data) {
    return new QueryInfo(data);
  }

  /**
   * Checks if any information was extracted
   */
  hasExtractedInfo() {
    return !!(this.title || this.author || this.keywords.length > 0);
  }
}
