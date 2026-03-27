import { useState, useRef, useEffect } from 'react';
import { NavLink } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { ManageKeysModal } from './ManageKeysModal';
import navIcon from '../assets/nav-icon.svg';

export function Navbar() {
  const { isAuthenticated, displayName, email, isOrgAdmin, logout } = useAuth();
  const [adminOpen, setAdminOpen] = useState(false);
  const [userOpen, setUserOpen] = useState(false);
  const [keysModalOpen, setKeysModalOpen] = useState(false);
  const adminRef = useRef<HTMLDivElement>(null);
  const userRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    function handleClickOutside(e: MouseEvent) {
      if (adminRef.current && !adminRef.current.contains(e.target as Node)) {
        setAdminOpen(false);
      }
      if (userRef.current && !userRef.current.contains(e.target as Node)) {
        setUserOpen(false);
      }
    }
    document.addEventListener('mousedown', handleClickOutside);
    return () => document.removeEventListener('mousedown', handleClickOutside);
  }, []);

  const linkClass = ({ isActive }: { isActive: boolean }) =>
    `px-3 py-2 rounded-md text-sm font-medium transition-colors ${
      isActive
        ? 'bg-gray-800 text-white'
        : 'text-gray-300 hover:bg-gray-700 hover:text-white'
    }`;

  return (
    <>
    <nav className="bg-gray-900 shadow-lg">
      <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
        <div className="flex h-16 items-center justify-between">
          {/* Left: Logo + Brand */}
          <div className="flex items-center gap-6">
            <NavLink to="/" className="flex items-center gap-2">
              <img src={navIcon} alt="Heimdall" className="h-8 w-8" />
              <span className="text-lg font-semibold text-white tracking-tight">
                Heimdall
              </span>
            </NavLink>

            {/* Nav links (authenticated only) */}
            {isAuthenticated && (
              <div className="flex items-center gap-1">
                <NavLink to="/" end className={linkClass}>
                  Vaults
                </NavLink>

                {isOrgAdmin && (
                  <div ref={adminRef} className="relative">
                    <button
                      onClick={() => setAdminOpen((v) => !v)}
                      className={`flex items-center gap-1 px-3 py-2 rounded-md text-sm font-medium transition-colors ${
                        adminOpen
                          ? 'bg-gray-800 text-white'
                          : 'text-gray-300 hover:bg-gray-700 hover:text-white'
                      }`}
                    >
                      Admin
                      <svg
                        className={`h-4 w-4 transition-transform ${adminOpen ? 'rotate-180' : ''}`}
                        fill="none"
                        viewBox="0 0 24 24"
                        strokeWidth={2}
                        stroke="currentColor"
                      >
                        <path strokeLinecap="round" strokeLinejoin="round" d="M19.5 8.25l-7.5 7.5-7.5-7.5" />
                      </svg>
                    </button>

                    {adminOpen && (
                      <div className="absolute left-0 z-20 mt-1 w-44 rounded-md bg-gray-800 py-1 shadow-xl ring-1 ring-black/20">
                        <NavLink
                          to="/admin/users"
                          onClick={() => setAdminOpen(false)}
                          className={({ isActive }) =>
                            `block px-4 py-2 text-sm ${isActive ? 'bg-gray-700 text-white' : 'text-gray-300 hover:bg-gray-700 hover:text-white'}`
                          }
                        >
                          Users
                        </NavLink>
                        <NavLink
                          to="/admin/vaults"
                          onClick={() => setAdminOpen(false)}
                          className={({ isActive }) =>
                            `block px-4 py-2 text-sm ${isActive ? 'bg-gray-700 text-white' : 'text-gray-300 hover:bg-gray-700 hover:text-white'}`
                          }
                        >
                          Vaults
                        </NavLink>
                        <NavLink
                          to="/admin/audit"
                          onClick={() => setAdminOpen(false)}
                          className={({ isActive }) =>
                            `block px-4 py-2 text-sm ${isActive ? 'bg-gray-700 text-white' : 'text-gray-300 hover:bg-gray-700 hover:text-white'}`
                          }
                        >
                          Audit Log
                        </NavLink>
                      </div>
                    )}
                  </div>
                )}
              </div>
            )}
          </div>

          {/* Right: User menu */}
          {isAuthenticated && (
            <div ref={userRef} className="relative">
              <button
                onClick={() => setUserOpen((v) => !v)}
                className="flex items-center gap-2 rounded-md px-3 py-2 text-sm font-medium text-gray-300 transition-colors hover:bg-gray-700 hover:text-white"
              >
                <div className="flex h-8 w-8 items-center justify-center rounded-full bg-indigo-600 text-xs font-bold text-white">
                  {(displayName ?? email ?? '?').charAt(0).toUpperCase()}
                </div>
                <span className="hidden sm:inline">
                  {displayName ?? email ?? 'User'}
                </span>
                <svg
                  className={`h-4 w-4 transition-transform ${userOpen ? 'rotate-180' : ''}`}
                  fill="none"
                  viewBox="0 0 24 24"
                  strokeWidth={2}
                  stroke="currentColor"
                >
                  <path strokeLinecap="round" strokeLinejoin="round" d="M19.5 8.25l-7.5 7.5-7.5-7.5" />
                </svg>
              </button>

              {userOpen && (
                <div className="absolute right-0 z-20 mt-1 w-48 rounded-md bg-gray-800 py-1 shadow-xl ring-1 ring-black/20">
                  <button
                    onClick={() => {
                      setUserOpen(false);
                      setKeysModalOpen(true);
                    }}
                    className="block w-full px-4 py-2 text-left text-sm text-gray-300 hover:bg-gray-700 hover:text-white"
                  >
                    Manage Keys
                  </button>
                  <hr className="my-1 border-gray-700" />
                  <button
                    onClick={() => {
                      setUserOpen(false);
                      logout();
                    }}
                    className="block w-full px-4 py-2 text-left text-sm text-red-400 hover:bg-gray-700 hover:text-red-300"
                  >
                    Logout
                  </button>
                </div>
              )}
            </div>
          )}
        </div>
      </div>
    </nav>
    <ManageKeysModal open={keysModalOpen} onClose={() => setKeysModalOpen(false)} />
    </>
  );
}
