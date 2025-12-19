import React, { useState, useRef } from 'react';
import { bookSearchApi } from './api';
import SearchBar from './components/SearchBar';
import SearchResults from './components/SearchResults';
import QueryInfo from './components/QueryInfo';
import './App.css';

function App() {
  const [query, setQuery] = useState('');
  const [results, setResults] = useState(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const searchBarRef = useRef(null);

  const handleSearch = async (searchQuery) => {
    if (!searchQuery.trim()) {
      return;
    }

    setQuery(searchQuery);
    setLoading(true);
    setError(null);
    setResults(null);

    try {
      const response = await bookSearchApi.searchBooks(searchQuery);

      if (response.isSuccessful()) {
        setResults(response);
      } else {
        setError(response.errorMessage || 'Search failed. Please try again.');
      }
    } catch (err) {
      console.error('Search error:', err);
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  const handleExampleClick = (exampleQuery) => {
    // Populate search bar with example query
    if (searchBarRef.current) {
      searchBarRef.current.setSearchValue(exampleQuery);
    }
  };

  return (
    <div className="App">
      <div className="container py-5">
        <header className="text-center mb-5">
          <h1 className="display-4 fw-bold mb-3" style={{ color: '#003087' }}>
            <i className="bi bi-book me-3"></i>
            Find That Book
          </h1>
          <p className="lead text-muted">
            AI-powered book search that understands natural language queries
          </p>
        </header>

        <SearchBar ref={searchBarRef} onSearch={handleSearch} loading={loading} />

        {loading && (
          <div className="text-center my-5">
            <div className="spinner-border text-primary" role="status" style={{ width: '3rem', height: '3rem' }}>
              <span className="visually-hidden">Searching...</span>
            </div>
            <p className="mt-3 text-muted">Searching for books...</p>
          </div>
        )}

        {error && (
          <div className="alert alert-danger mt-4" role="alert">
            <i className="bi bi-exclamation-triangle-fill me-2"></i>
            {error}
          </div>
        )}

        {results && !loading && (
          <>
            {results.queryInfo && (
              <QueryInfo queryInfo={results.queryInfo} originalQuery={query} />
            )}

            {results.hasMatches() ? (
              <SearchResults matches={results.matches} />
            ) : (
              <div className="alert alert-info mt-4" role="alert">
                <i className="bi bi-info-circle-fill me-2"></i>
                No books found matching your search. Try a different query or be more specific.
              </div>
            )}
          </>
        )}

        {!results && !loading && !error && (
          <div className="text-center mt-5 text-muted">
            <i className="bi bi-search" style={{ fontSize: '4rem', opacity: 0.3 }}></i>
            <p className="mt-3">Enter a search query to find books</p>
            <div className="mt-4">
              <p className="fw-bold mb-2">Try searching for:</p>
              <div className="d-flex flex-wrap justify-content-center gap-2">
                <button 
                  className="btn btn-outline-secondary btn-sm"
                  onClick={() => handleExampleClick('tolkien hobbit illustrated deluxe 1937')}
                >
                  tolkien hobbit illustrated deluxe 1937
                </button>
                <button 
                  className="btn btn-outline-secondary btn-sm"
                  onClick={() => handleExampleClick('dickens tale two cities')}
                >
                  dickens tale two cities
                </button>
                <button 
                  className="btn btn-outline-secondary btn-sm"
                  onClick={() => handleExampleClick('agatha christie mystery')}
                >
                  agatha christie mystery
                </button>
              </div>
            </div>
          </div>
        )}
      </div>

      <footer className="text-center text-muted py-4 mt-5 border-top">
        <p className="mb-0">
          Powered by <strong>Gemini AI</strong> and <strong>Open Library</strong>
        </p>
      </footer>
    </div>
  );
}

export default App;
