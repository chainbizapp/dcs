'use client';

import React from 'react';

interface PDFPreviewModalProps {
  isOpen: boolean;
  onClose: () => void;
  pdfUrl: string;
  title: string;
}

export function PDFPreviewModal({ isOpen, onClose, pdfUrl, title }: PDFPreviewModalProps) {
  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4 sm:p-6 lg:p-8">
      {/* Backdrop */}
      <div 
        className="absolute inset-0 bg-gray-900/60 backdrop-blur-sm transition-opacity" 
        onClick={onClose}
      />

      {/* Modal Content */}
      <div className="relative bg-white w-full h-full max-w-6xl rounded-2xl shadow-2xl flex flex-col overflow-hidden animate-in fade-in zoom-in duration-200">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b bg-gray-50/50">
          <div className="flex items-center gap-3">
            <div className="bg-blue-600 p-2 rounded-lg text-white shadow-sm">
              <span className="text-xl">📕</span>
            </div>
            <div>
              <h3 className="text-lg font-bold text-gray-900 leading-none">Document Preview</h3>
              <p className="text-xs text-gray-500 mt-1 truncate max-w-md">{title}</p>
            </div>
          </div>
          <button 
            onClick={onClose}
            className="p-2 hover:bg-gray-200 rounded-full transition-colors text-gray-500 hover:text-gray-800"
            title="Close Preview"
          >
            <span className="text-2xl leading-none">×</span>
          </button>
        </div>

        {/* PDF Viewer Body */}
        <div className="flex-1 bg-gray-100 relative">
          <iframe 
            src={`${pdfUrl}#toolbar=0`} 
            className="w-full h-full border-none shadow-inner"
            title="PDF Viewer"
          />
        </div>

        {/* Footer (Optional) */}
        <div className="px-6 py-3 border-t bg-gray-50 flex justify-end gap-3 text-xs text-gray-400">
          <span>You are viewing an immutable rendition of this version.</span>
        </div>
      </div>
    </div>
  );
}
