import React, { useState } from 'react';

function QueryInfo({ queryInfo, originalQuery }) {
  const [isExpanded, setIsExpanded] = useState(false);
  const { title, author, keywords } = queryInfo;

  const hasExtractedInfo = title || author || (keywords && keywords.length > 0);

  if (!hasExtractedInfo) {
    return null;
  }

  return (
    <div className="card bg-light border-0 shadow-sm mb-4">
      <div className="card-body">
        <div className="d-flex justify-content-between align-items-center">
          <h6 className="mb-0">
            <i className="bi bi-robot text-primary me-2"></i>
            AI Query Analysis
          </h6>
          <button
            className="btn btn-sm btn-link text-decoration-none"
            onClick={() => setIsExpanded(!isExpanded)}
          >
            {isExpanded ? (
              <>
                <i className="bi bi-chevron-up me-1"></i>
                Hide
              </>
            ) : (
              <>
                <i className="bi bi-chevron-down me-1"></i>
                Show Details
              </>
            )}
          </button>
        </div>

        {isExpanded && (
          <div className="mt-3">
            <div className="mb-2">
              <small className="text-muted">Original Query:</small>
              <div className="font-monospace bg-white p-2 rounded border">
                "{originalQuery}"
              </div>
            </div>

            <div className="row g-2 mt-2">
              {title && (
                <div className="col-md-4">
                  <div className="p-2 bg-white rounded border">
                    <small className="text-muted d-block mb-1">
                      <i className="bi bi-book me-1"></i>
                      Extracted Title
                    </small>
                    <strong>{title}</strong>
                  </div>
                </div>
              )}

              {author && (
                <div className="col-md-4">
                  <div className="p-2 bg-white rounded border">
                    <small className="text-muted d-block mb-1">
                      <i className="bi bi-person me-1"></i>
                      Extracted Author
                    </small>
                    <strong>{author}</strong>
                  </div>
                </div>
              )}

              {keywords && keywords.length > 0 && (
                <div className="col-md-4">
                  <div className="p-2 bg-white rounded border">
                    <small className="text-muted d-block mb-1">
                      <i className="bi bi-tags me-1"></i>
                      Keywords
                    </small>
                    <div className="d-flex flex-wrap gap-1">
                      {keywords.map((keyword, index) => (
                        <span key={index} className="badge bg-secondary">
                          {keyword}
                        </span>
                      ))}
                    </div>
                  </div>
                </div>
              )}
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

export default QueryInfo;
