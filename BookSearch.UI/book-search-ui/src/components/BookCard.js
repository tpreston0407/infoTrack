import React from 'react';

function BookCard({ book, rank }) {
  const {
    title,
    author,
    firstPublishYear,
    coverImageUrl,
    explanation,
    openLibraryUrl,
    openLibraryWorkId,
    openLibraryAuthorId
  } = book;

  return (
    <div className="card shadow-sm h-100 book-card">
      <div className="card-body">
        <div className="row">
          {/* Rank Badge */}
          <div className="col-auto">
            <div className="rank-badge">
              <span
                className="badge rounded-circle d-flex align-items-center justify-content-center"
                style={{
                  width: '40px',
                  height: '40px',
                  fontSize: '1.2rem',
                  padding: '0',
                  lineHeight: '1',
                  backgroundColor: '#e9ecef',
                  color: '#495057',
                  fontWeight: '600'
                }}
              >
                {rank}
              </span>
            </div>
          </div>

          {/* Cover Image */}
          {coverImageUrl && (
            <div className="col-auto">
              <img
                src={coverImageUrl}
                alt={`${title} cover`}
                className="book-cover shadow-sm"
                style={{ width: '100px', height: '150px', objectFit: 'cover' }}
                onError={(e) => {
                  e.target.style.display = 'none';
                }}
              />
            </div>
          )}

          {/* Book Details */}
          <div className="col">
            <div className="d-flex flex-column h-100">
              {/* Title */}
              <h5 className="card-title mb-2 fw-bold text-primary">
                {title}
              </h5>

              {/* Author and Year */}
              <div className="mb-3">
                <p className="mb-1">
                  <i className="bi bi-person-fill text-muted me-2"></i>
                  <strong>Author:</strong> {author}
                </p>
                {firstPublishYear && (
                  <p className="mb-1">
                    <i className="bi bi-calendar-fill text-muted me-2"></i>
                    <strong>First Published:</strong> {firstPublishYear}
                  </p>
                )}
              </div>

              {/* Explanation */}
              {explanation && (
                <div className="alert alert-light border mb-3" role="alert">
                  <i className="bi bi-lightbulb-fill text-warning me-2"></i>
                  <strong>Why this match:</strong> {explanation}
                </div>
              )}

              {/* Links */}
              <div className="mt-auto">
                <div className="d-flex flex-wrap gap-2">
                  {openLibraryUrl && (
                    <a
                      href={openLibraryUrl}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="btn btn-sm btn-outline-primary"
                    >
                      <i className="bi bi-box-arrow-up-right me-1"></i>
                      View on Open Library
                    </a>
                  )}
                  {openLibraryAuthorId && (
                    <a
                      href={`https://openlibrary.org${openLibraryAuthorId}`}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="btn btn-sm btn-outline-secondary"
                    >
                      <i className="bi bi-person-badge me-1"></i>
                      Author Page
                    </a>
                  )}
                </div>

                {/* Metadata (Work ID) */}
                {openLibraryWorkId && (
                  <div className="mt-2">
                    <small className="text-muted">
                      <i className="bi bi-tag me-1"></i>
                      Work ID: {openLibraryWorkId}
                    </small>
                  </div>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}

export default BookCard;
