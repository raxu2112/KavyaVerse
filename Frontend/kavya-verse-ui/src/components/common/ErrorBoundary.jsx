import { Component } from 'react';
import { RefreshCw } from 'lucide-react';

export default class ErrorBoundary extends Component {
  constructor(props) {
    super(props);
    this.state = { hasError: false };
  }

  static getDerivedStateFromError() {
    return { hasError: true };
  }

  render() {
    if (this.state.hasError) {
      return (
        <div className="flex min-h-screen items-center justify-center bg-[#EAD8B5] px-4 text-center text-[#2A180B] dark:bg-[#140E0A] dark:text-[#F2E4C6]">
          <div className="max-w-md rounded-3xl border-2 border-[#C8A569] bg-[#F7ECCE] p-8 shadow-sm dark:border-[#5A4223] dark:bg-[#1E1510]">
            <h1 className="font-display text-3xl font-bold">Scroll Could Not Unfurl</h1>
            <p className="font-poetry mt-2 text-sm text-[#5E4226] dark:text-[#C4AC86]">
              A page module encountered an error while rendering. Reload to continue reading and writing.
            </p>
            <button
              type="button"
              onClick={() => window.location.reload()}
              className="mt-5 inline-flex items-center gap-2 rounded-full border border-[#B3822B] bg-[#7C1B1B] px-5 py-2.5 text-sm font-semibold text-[#FCF3DE] hover:brightness-110"
            >
              <RefreshCw className="h-4 w-4" /> Reload KavyaVerse
            </button>
          </div>
        </div>
      );
    }

    return this.props.children;
  }
}
