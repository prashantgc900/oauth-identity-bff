import { Navigate } from "react-router";
import { useAuth } from "../context/AuthContext";
import SessionStatus from "./SessionStatus";

export default function GuestRoute({ children }) {
  const { isAuthenticated, isLoading } = useAuth();

  if (isLoading) {
    return <SessionStatus>Loading Session...</SessionStatus>;
  }

  if (isAuthenticated) {
    return <Navigate to={"/dashboard"} replace />;
  }

  return children;
}
