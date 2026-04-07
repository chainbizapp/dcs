'use client';

function formatBytes(bytes: number): string {
  if (bytes < 1024)        return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

interface FileRowProps {
  label: string;
  file: { fileName: string; fileSizeBytes: number };
  downloadUrl: string;
  colorClass: string;
  badgeClass: string;
  hint: string;
  onPreview?: () => void;
  onDownload?: () => void;
}

export function FileRow({
  label, file, downloadUrl, colorClass, badgeClass, hint, onPreview, onDownload,
}: FileRowProps) {
  return (
    <div className={`flex items-center gap-3 p-3 border rounded-md ${colorClass} shadow-sm transition-all hover:shadow-md`}>
      <div className="flex-1 min-w-0">
        <p className="text-[10px] font-bold uppercase tracking-wider opacity-50 mb-0.5">{label}</p>
        <p className="text-sm font-semibold truncate text-gray-900" title={file.fileName}>{file.fileName}</p>
        <p className="text-[11px] opacity-60 font-medium">
          {formatBytes(file.fileSizeBytes)} <span className="mx-1">•</span> {hint}
        </p>
      </div>
      <div className="flex items-center gap-2">
        {onPreview && (
          <button
            onClick={(e) => { e.preventDefault(); onPreview(); }}
            className="px-3 py-1.5 bg-white border border-gray-200 text-gray-700 text-[11px] font-bold rounded shadow-sm hover:bg-gray-50 hover:border-gray-300 transition-all active:scale-95"
          >
            Preview
          </button>
        )}
        {onDownload ? (
          <button
            onClick={(e) => { e.preventDefault(); onDownload(); }}
            className={`px-3 py-1.5 text-white text-[11px] font-bold rounded shadow-sm transition-all active:scale-95 ${badgeClass}`}
          >
            Download
          </button>
        ) : (
          <a
            href={downloadUrl}
            className={`px-3 py-1.5 text-white text-[11px] font-bold rounded shadow-sm transition-all ${badgeClass}`}
            target="_blank"
            rel="noopener noreferrer"
          >
            Download
          </a>
        )}
      </div>
    </div>
  );
}
