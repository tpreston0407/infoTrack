import React, { useState, forwardRef, useImperativeHandle } from 'react';

const SearchBar = forwardRef(({ onSearch, loading }, ref) => {
  const [inputValue, setInputValue] = useState('');

  // Expose setSearchValue method to parent component
  useImperativeHandle(ref, () => ({
    setSearchValue: (value) => {
      setInputValue(value);
    }
  }));

  const handleSubmit = (e) => {
    e.preventDefault();
    if (inputValue.trim()) {
      onSearch(inputValue);
    }
  };

  const handleClear = () => {
    setInputValue('');
  };

  return (
    <form onSubmit={handleSubmit} className="mb-4">
      <div className="row g-2">
        <div className="col">
          <div className="input-group input-group-lg">
            <span className="input-group-text bg-white">
              <i className="bi bi-search"></i>
            </span>
            <input
              type="text"
              className="form-control"
              placeholder="Search for a book... (e.g., 'tolkien hobbit illustrated 1937')"
              value={inputValue}
              maxLength={200}
              onChange={(e) => setInputValue(e.target.value)}
              disabled={loading}
              autoFocus
            />
            {inputValue && (
              <button
                type="button"
                className="btn btn-outline-secondary"
                onClick={handleClear}
                disabled={loading}
              >
                <i className="bi bi-x-lg"></i>
              </button>
            )}
          </div>
          <div className="form-text mt-2">
            Use natural language: author names, titles, years, edition types (illustrated, deluxe), or topics
          </div>
        </div>
        <div className="col-auto">
          <button
            type="submit"
            className="btn btn-primary btn-lg px-4"
            disabled={loading || !inputValue.trim()}
          >
            {loading ? (
              <>
                <span className="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>
                Searching...
              </>
            ) : (
              <>
                <i className="bi bi-search me-2"></i>
                Search
              </>
            )}
          </button>
        </div>
      </div>
    </form>
  );
});

SearchBar.displayName = 'SearchBar';

export default SearchBar;
