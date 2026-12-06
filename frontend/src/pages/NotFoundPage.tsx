import { Link } from 'react-router-dom'

export default function NotFoundPage() {
  return (
    <div className="mx-auto max-w-md py-16 text-center">
      <p className="text-sm font-semibold tracking-widest text-blue-400">404</p>
      <h1 className="mt-2 text-2xl font-bold">Page not found</h1>
      <Link to="/" className="mt-6 inline-block text-sm text-blue-400 hover:underline">
        Back to the dashboard
      </Link>
    </div>
  )
}
