import { Link } from 'react-router-dom'

export default function ForbiddenPage() {
  return (
    <div className="mx-auto max-w-md py-16 text-center">
      <p className="text-sm font-semibold tracking-widest text-red-400">403</p>
      <h1 className="mt-2 text-2xl font-bold">No permission</h1>
      <p className="mt-2 text-slate-400">
        Your role does not have access to this page.
      </p>
      <Link to="/" className="mt-6 inline-block text-sm text-blue-400 hover:underline">
        Back to the dashboard
      </Link>
    </div>
  )
}
