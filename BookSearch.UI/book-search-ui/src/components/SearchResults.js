import React from 'react';
import BookCard from './BookCard';

function SearchResults({ matches }) {
  return (
    <div className="mt-4">
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h3 className="mb-0">
          <i className="bi bi-collection me-2"></i>
          Search Results
        </h3>
        <span className="badge rounded-pill" style={{ backgroundColor: '#003087', color: 'white' }}>
          {matches.length} {matches.length === 1 ? 'match' : 'matches'}
        </span>
      </div>

      <div className="row row-cols-1 g-4">
        {matches.map((book, index) => (
          <div key={`${book.openLibraryWorkId}-${index}`} className="col">
            <BookCard book={book} rank={index + 1} />
          </div>
        ))}
      </div>
    </div>
  );
}

export default SearchResults;
