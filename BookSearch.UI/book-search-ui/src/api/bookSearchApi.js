import axios from 'axios';
import { BookSearchRequest, BookSearchResponse } from './models';

/**
 * API service for book search operations
 */
class BookSearchApi {
  constructor() {
    this.baseUrl = process.env.REACT_APP_API_URL || 'https://localhost:7001';
    this.apiClient = axios.create({
      baseURL: this.baseUrl,
      headers: {
        'Content-Type': 'application/json',
      },
    });
  }

  /**
   * Searches for books based on a query
   * @param {string} query - The search query
   * @returns {Promise<BookSearchResponse>} The search results
   */
  async searchBooks(query) {
    try {
      const request = new BookSearchRequest(query);

      if (!request.isValid()) {
        throw new Error('Invalid search query');
      }

      const response = await this.apiClient.post('/api/books/search', request.toJSON());

      return BookSearchResponse.fromApiResponse(response.data);
    } catch (error) {
      // Handle different types of errors
      if (error.response) {
        // Server responded with error status
        throw new Error(error.response.data?.message || error.response.statusText);
      } else if (error.request) {
        // Request was made but no response received
        throw new Error('Unable to reach the server. Please check your connection and ensure the API is running.');
      } else {
        // Something else went wrong
        throw new Error(error.message || 'An unexpected error occurred. Please try again.');
      }
    }
  }

  /**
   * Gets the base URL of the API
   * @returns {string} The API base URL
   */
  getBaseUrl() {
    return this.baseUrl;
  }
}

// Export a singleton instance
export default new BookSearchApi();
