import { Navigate, Outlet } from "react-router";
import { useAuth } from "../context/AuthContext";
import SessionStatus from "./SessionStatus";

export default function ProtectedRoute() {
  const { isAuthenticated, isLoading } = useAuth();

  if (isLoading) {
    return <SessionStatus>Loading Session....</SessionStatus>;
  }

  if (!isAuthenticated) {
    return <Navigate to={"/login"} replace />;
  }

  return <Outlet />;
}
