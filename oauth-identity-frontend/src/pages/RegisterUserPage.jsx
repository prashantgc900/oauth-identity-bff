import { useState } from "react";
import { Link } from "react-router";
import { registerApi } from "../api/authApi";
import "../styles/card.css";
import "../styles/form.css";
import "../styles/feedback.css";
import "./RegisterUserPage.css";

export default function RegisterUserPage() {
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [isRegistering, setIsRegistering] = useState(false);
  const [successMessage, setSuccessMessage] = useState("");
  const [error, setError] = useState("");

  const handleRegisterUser = async (e) => {
    e.preventDefault();
    setIsRegistering(true);
    setSuccessMessage("");
    setError("");

    try {
      const registerResponse = await registerApi(
        firstName,
        lastName,
        email,
        password,
      );
      setSuccessMessage(registerResponse.message);
    } catch (error) {
      console.error(error);
      setError(error.response?.data?.detail ?? "Error in registering user");
    } finally {
      setIsRegistering(false);
    }
  };

  return (
    <main className="auth-card">
      <h1>Register User Page</h1>
      <form className="auth-form register-form" onSubmit={handleRegisterUser}>
        <div className="field">
          <label htmlFor="firstName">First Name</label>
          <input
            id="firstName"
            type="text"
            placeholder="First Name"
            value={firstName}
            onChange={(e) => setFirstName(e.target.value)}
            required
          />
        </div>
        <div className="field">
          <label htmlFor="lastName">Last Name</label>
          <input
            id="lastName"
            type="text"
            placeholder="Last Name"
            value={lastName}
            onChange={(e) => setLastName(e.target.value)}
            required
          />
        </div>
        <div className="field field-span">
          <label htmlFor="email">Email</label>
          <input
            id="email"
            type="email"
            placeholder="Email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
          />
        </div>
        <div className="field field-span">
          <label htmlFor="password">Password</label>
          <input
            id="password"
            type="password"
            placeholder="Password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </div>
        <button
          className="btn btn-primary"
          type="submit"
          disabled={isRegistering}
        >
          {isRegistering ? "Registering User..." : "Register User"}
        </button>
      </form>
      {error && (
        <p className="alert" role="alert">
          {error}
        </p>
      )}
      {successMessage && (
        <p className="status" role="status">
          {successMessage}
        </p>
      )}
      <Link to={"/login"}>Back To Login</Link>
    </main>
  );
}
